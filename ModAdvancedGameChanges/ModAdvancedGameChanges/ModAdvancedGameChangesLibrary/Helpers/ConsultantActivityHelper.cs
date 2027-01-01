using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Activities of idle employees (doctors, nurses, lab specialists, janitors) in the Consultant room
    /// and of idle lab specialists in on-call rooms of radiology and medical laboratories, doctors in on-call rooms and nurses in nurse stations:
    /// - reading: takes a book from a bookcase (bookshelf when no bookcase is free) and reads it on a sofa, or at own desk when no sofa is free,
    /// - printing: works on documents at own computer, then takes them from a printer,
    /// - resting (only in on-call rooms and nurse stations): sits on a sofa, watches TV when there is one in the room,
    /// - supply check (only in nurse stations, planned by <see cref="SupplyCheckHelper"/>): opens an equipment cabinet, scrubs shelf and warming cabinet, writes a record at own desk.
    /// The behavior stays in idle state, so the employee can be called at any time: every change of the state cancels the activity
    /// (<see cref="Cancel"/> is called from SwitchState prefixes). Lab specialists of medical laboratories look for samples and tests
    /// also during the activity (see <see cref="CanBeInterrupted"/>).
    /// </summary>
    /// <remarks>
    /// Activities are not saved. After loading a saved game the activity is recognized by the used object, seat and animation, which are saved
    /// (see <see cref="TryRestore"/>), otherwise the consultant away from the desk returns to it (see <see cref="ReturnToDesk"/>).
    /// </remarks>
    public static class ConsultantActivityHelper
    {
        public enum ActivityType
        {
            None,
            Reading,
            Printing,
            Resting,
            SupplyCheck
        }

        private enum Phase
        {
            WritingDocuments,
            GoingToObject,
            UsingObject,
            GoingToSeat,
            Reading,
            Resting,
            WritingRecord
        }

        private class Activity
        {
            public ActivityType m_type;
            public Phase m_phase;
            // bookcase, printer or furniture with supplies
            public TileObject m_object;
            // sofa or own work chair
            public TileObject m_seat;
            // end of writing (documents, record), reading or resting (hours)
            public float m_end;
            // resting with TV
            public bool m_television;
            // supply check: nurse station, index of the current kind of furniture, number of already checked kinds (all and optional)
            public Room m_room;
            public int m_furniture;
            public int m_checked;
            public int m_checkedOptional;
        }

        private static readonly Dictionary<Entity, Activity> m_activities = new Dictionary<Entity, Activity>();

        // time of the last finished activity (hours), the consultant does not start another one right after it
        private static readonly Dictionary<Entity, float> m_lastEnds = new Dictionary<Entity, float>();

        private const float PauseMinutes = 5f;
        private const float WritingMinutesMinimum = 2f;
        private const float WritingMinutesMaximum = 5f;

        /// <summary>
        /// Checks if the employee uses bookcases, sofas and printers of his/her workroom, when he/she is idle:
        /// everybody in the Consultant room, lab specialists in on-call rooms of radiology and medical laboratories, doctors in on-call rooms, nurses in nurse stations.
        /// </summary>
        private static bool HasActivities(EmployeeComponent employeeComponent)
        {
            return ConsultantTrainingHelper.IsConsultant(employeeComponent)
                || ConsultantActivityHelper.CanRest(employeeComponent);
        }

        /// <summary>
        /// Checks if the employee works in any on-call room or nurse station, such employee can also rest on a sofa when he/she is idle.
        /// </summary>
        private static bool CanRest(EmployeeComponent employeeComponent)
        {
            return ConsultantActivityHelper.IsOnCallLabSpecialist(employeeComponent)
                || OnCallRoomHelper.IsDoctorInOnCallRoom(employeeComponent)
                || OnCallRoomHelper.IsNurseInNursesStation(employeeComponent);
        }

        /// <summary>
        /// Checks if the doctor or nurse still has a patient (e.g. work started in a saved game).
        /// </summary>
        private static bool HasPatient(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>()?.CurrentPatient != null)
                || (employee.GetComponent<BehaviorNurse>()?.CurrentPatient != null);
        }

        private static bool IsOnCallLabSpecialist(EmployeeComponent employeeComponent)
        {
            BehaviorLabSpecialist labSpecialist = employeeComponent.m_entity.GetComponent<BehaviorLabSpecialist>();

            return (labSpecialist != null)
                && (LaboratoryHelper.IsLaboratorySpecialist(labSpecialist)
                    || RadiologyOnCallRoomHelper.IsRadiologyOnCallRoom(employeeComponent.GetHomeRoomType()));
        }

        /// <summary>
        /// Checks if other work can be started now instead of the activity: the employee is sitting (reading, resting, writing of documents).
        /// Taking of a book or documents takes only a moment, it is finished first.
        /// </summary>
        public static bool CanBeInterrupted(Entity employee)
        {
            Activity activity;
            return ConsultantActivityHelper.m_activities.TryGetValue(employee, out activity)
                && ((activity.m_phase == Phase.WritingDocuments) || (activity.m_phase == Phase.Reading) || (activity.m_phase == Phase.Resting))
                && (!employee.GetComponent<WalkComponent>().IsBusy());
        }

        /// <summary>
        /// Checks if the idle employee can leave everything for a collapsed patient: any activity in on-call room or nurse station is interrupted
        /// at any time (also checking of supplies, walking and using of an object), only sitting down and standing up is finished first.
        /// </summary>
        public static bool CanBeInterruptedByCollapse(Entity employee)
        {
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();

            if (!ConsultantActivityHelper.IsActive(employee))
            {
                return (!walkComponent.IsBusy()) && (!employee.GetComponent<UseComponent>().IsBusy());
            }

            if (!ConsultantActivityHelper.CanRest(employee.GetComponent<EmployeeComponent>()))
            {
                // Consultant room
                return ConsultantActivityHelper.CanBeInterrupted(employee);
            }

            return (!walkComponent.IsBusy())
                || (walkComponent.m_state.m_walkState == WalkState.DestinationSet)
                || (walkComponent.m_state.m_walkState == WalkState.Walking);
        }

        /// <summary>
        /// Checks if the employee is reading, printing or resting (including walking).
        /// </summary>
        public static bool IsActive(Entity consultant)
        {
            return ConsultantActivityHelper.m_activities.ContainsKey(consultant);
        }

        /// <summary>
        /// Gets the activity of idle employee for the computer at his/her desk: it is used for work when printing or checking supplies,
        /// it is turned off when the employee leaves the desk to read a book or to rest.
        /// </summary>
        public static WorkDeskComputerHelper.Activity GetComputerActivity(Entity employee)
        {
            Activity activity;
            if (!ConsultantActivityHelper.m_activities.TryGetValue(employee, out activity))
            {
                return WorkDeskComputerHelper.Activity.Idle;
            }

            return ((activity.m_type == ActivityType.Printing) || (activity.m_type == ActivityType.SupplyCheck)) ? WorkDeskComputerHelper.Activity.Working : WorkDeskComputerHelper.Activity.OwnTime;
        }

        /// <summary>
        /// Gets status text of the activity, <c>null</c> when there is none.
        /// </summary>
        public static string GetStatusText(Entity consultant)
        {
            Activity activity;
            if ((consultant == null) || (!ConsultantActivityHelper.m_activities.TryGetValue(consultant, out activity)))
            {
                return null;
            }

            string status;

            switch (activity.m_type)
            {
                case ActivityType.Reading:
                    status = Localizations.Mod.Scripts.ConsultantActivity.AGC_EMPLOYEE_STATE_CONSULTANT_READING;
                    break;
                case ActivityType.Printing:
                    status = Localizations.Mod.Scripts.ConsultantActivity.AGC_EMPLOYEE_STATE_CONSULTANT_PRINTING;
                    break;
                case ActivityType.SupplyCheck:
                    status = Localizations.Mod.Scripts.ConsultantActivity.AGC_EMPLOYEE_STATE_NURSE_SUPPLY_CHECK;
                    break;
                default:
                    status = activity.m_television
                        ? Localizations.Mod.Scripts.ConsultantActivity.AGC_EMPLOYEE_STATE_ON_CALL_WATCHING_TV
                        : Localizations.Mod.Scripts.ConsultantActivity.AGC_EMPLOYEE_STATE_ON_CALL_RESTING;
                    break;
            }

            return StringTable.GetInstance().GetLocalizedText(status, new string[0]);
        }

        /// <summary>
        /// Randomly chooses an activity for the employee sitting idle at own desk, planned supply check is first. Nothing is started nor reserved.
        /// </summary>
        /// <returns><see cref="ActivityType.None"/> for employees without activities, when the employee is needed elsewhere,
        /// or when the equipment is not free.</returns>
        public static ActivityType Choose(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            if ((!ConsultantActivityHelper.HasActivities(employeeComponent))
                || employee.GetComponent<ProcedureComponent>().IsBusy()
                || ConsultantActivityHelper.HasPatient(employee)
                || ConsultantActivityHelper.IsNeededAtDesk(employee)
                || TraineeExamHelper.IsShiftOver(employee)
                || NeedsHelper.HasCriticalNeedOrBreak(employee))
            {
                return ActivityType.None;
            }

            if (SupplyCheckHelper.IsNeeded(employeeComponent)
                && (ConsultantActivityHelper.GetClosest(employee, ConsultantActivityHelper.FindFreeObjects(employee, SupplyCheckHelper.FurnitureTags[0])) != null))
            {
                return ActivityType.SupplyCheck;
            }

            float lastEnd;
            float now = ConsultantActivityHelper.GetNow();
            if (ConsultantActivityHelper.m_lastEnds.TryGetValue(employee, out lastEnd)
                && (now >= lastEnd)
                && ((now - lastEnd) < (ConsultantActivityHelper.PauseMinutes / 60f)))
            {
                return ActivityType.None;
            }

            int random = UnityEngine.Random.Range(0, 100);
            int readingChance = Tweakable.Mod.ConsultantReadingChancePercent();
            int printingChance = Tweakable.Mod.ConsultantPrintingChancePercent();

            if (random < readingChance)
            {
                return (ConsultantActivityHelper.FindFreeBookcase(employee) != null) ? ActivityType.Reading : ActivityType.None;
            }

            if (random < (readingChance + printingChance))
            {
                return (ConsultantActivityHelper.FindFreePrinter(employee) != null) ? ActivityType.Printing : ActivityType.None;
            }

            if (ConsultantActivityHelper.CanRest(employeeComponent)
                && (random < (readingChance + printingChance + Tweakable.Mod.OnCallRestingChancePercent())))
            {
                return (ConsultantActivityHelper.FindFreeSofa(employee) != null) ? ActivityType.Resting : ActivityType.None;
            }

            return ActivityType.None;
        }

        /// <summary>
        /// Starts going for a book.
        /// </summary>
        public static void StartReading(Entity consultant)
        {
            Activity activity = new Activity() { m_type = ActivityType.Reading };

            ConsultantActivityHelper.m_activities[consultant] = activity;
            ConsultantActivityHelper.GoToObject(consultant, activity, ConsultantActivityHelper.FindFreeBookcase(consultant));
        }

        /// <summary>
        /// Starts writing of documents, the caller plays the typing animation.
        /// </summary>
        public static void StartPrinting(Entity consultant)
        {
            ConsultantActivityHelper.m_activities[consultant] = new Activity()
            {
                m_type = ActivityType.Printing,
                m_phase = Phase.WritingDocuments,
                m_end = ConsultantActivityHelper.GetNow()
                    + (UnityEngine.Random.Range(ConsultantActivityHelper.WritingMinutesMinimum, ConsultantActivityHelper.WritingMinutesMaximum) / 60f)
            };

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, preparing documents for printing");
        }

        /// <summary>
        /// Starts going to a sofa.
        /// </summary>
        public static void StartResting(Entity employee)
        {
            Activity activity = new Activity()
            {
                m_type = ActivityType.Resting,
                m_phase = Phase.GoingToSeat,
                m_seat = ConsultantActivityHelper.FindFreeSofa(employee)
            };

            ConsultantActivityHelper.m_activities[employee] = activity;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, going to rest on {activity.m_seat.m_state.m_gameDBObject.Entry.DatabaseID}");

            employee.GetComponent<WalkComponent>().GoSit(activity.m_seat, MovementType.WALKING);
        }

        /// <summary>
        /// Starts checking of supplies in the nurse station.
        /// </summary>
        public static void StartSupplyCheck(Entity nurse)
        {
            EmployeeComponent employeeComponent = nurse.GetComponent<EmployeeComponent>();
            Activity activity = new Activity()
            {
                m_type = ActivityType.SupplyCheck,
                m_room = employeeComponent.m_state.m_homeRoom.GetEntity(),
                m_furniture = -1
            };

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, checking supplies");

            SupplyCheckHelper.SetStarted(employeeComponent);
            ConsultantActivityHelper.m_activities[nurse] = activity;
            ConsultantActivityHelper.GoToNextSupplies(nurse, activity);
        }

        /// <summary>
        /// Updates the running activity. Needs and going home are checked by the caller.
        /// </summary>
        public static void Update(Entity consultant)
        {
            Activity activity;
            if (!ConsultantActivityHelper.m_activities.TryGetValue(consultant, out activity))
            {
                return;
            }

            // reading and printing belong to the idle time before own training session
            ConsultantTrainingHelper.KeepIdleTime(consultant, 0f);

            WalkComponent walkComponent = consultant.GetComponent<WalkComponent>();
            UseComponent useComponent = consultant.GetComponent<UseComponent>();

            if (walkComponent.IsBusy())
            {
                return;
            }

            if (ConsultantActivityHelper.IsNeededAtDesk(consultant))
            {
                if (activity.m_type == ActivityType.SupplyCheck)
                {
                    SupplyCheckHelper.SetNotFinished(activity.m_room);
                }

                ConsultantActivityHelper.End(consultant, "needed at desk");
                return;
            }

            switch (activity.m_phase)
            {
                case Phase.WritingDocuments:
                    if (ConsultantActivityHelper.GetNow() >= activity.m_end)
                    {
                        ConsultantActivityHelper.GoToObject(consultant, activity, ConsultantActivityHelper.FindFreePrinter(consultant));
                    }
                    break;

                case Phase.GoingToObject:
                    if ((walkComponent.m_state.m_walkState == WalkState.NoPath)
                        || (useComponent.m_state.m_reservedObject == null)
                        || (useComponent.m_state.m_reservedObject.GetEntity() != activity.m_object))
                    {
                        if (activity.m_type == ActivityType.SupplyCheck)
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, furniture not accessible, skipped");

                            ConsultantActivityHelper.Release(consultant, activity);
                            ConsultantActivityHelper.GoToNextSupplies(consultant, activity);
                            break;
                        }

                        ConsultantActivityHelper.End(consultant, "object not accessible");
                        break;
                    }

                    useComponent.Activate(UseComponentMode.SINGLE_USE);
                    activity.m_phase = Phase.UsingObject;
                    break;

                case Phase.UsingObject:
                    if (useComponent.IsBusy())
                    {
                        break;
                    }

                    if (activity.m_type == ActivityType.Printing)
                    {
                        ConsultantActivityHelper.End(consultant, "documents printed");
                        break;
                    }

                    if (activity.m_type == ActivityType.SupplyCheck)
                    {
                        activity.m_checked++;
                        activity.m_checkedOptional += (activity.m_furniture > 0) ? 1 : 0;
                        ConsultantActivityHelper.GoToNextSupplies(consultant, activity);
                        break;
                    }

                    activity.m_seat = ConsultantActivityHelper.FindFreeSofa(consultant) ?? consultant.GetComponent<EmployeeComponent>().GetWorkChair();
                    if ((activity.m_seat == null) || ((activity.m_seat.User != null) && (activity.m_seat.User != consultant)))
                    {
                        ConsultantActivityHelper.End(consultant, "no free seat");
                        break;
                    }

                    walkComponent.GoSit(activity.m_seat, MovementType.WALKING);
                    activity.m_phase = Phase.GoingToSeat;
                    break;

                case Phase.GoingToSeat:
                    if (!walkComponent.IsSittingOn(activity.m_seat))
                    {
                        ConsultantActivityHelper.End(consultant, "seat not accessible");
                        break;
                    }

                    if (activity.m_type == ActivityType.Resting)
                    {
                        ConsultantActivityHelper.SitAndRest(consultant, activity);
                        break;
                    }

                    if (activity.m_type == ActivityType.SupplyCheck)
                    {
                        ConsultantActivityHelper.StartWritingRecord(consultant, activity);
                        break;
                    }

                    int minutes = UnityEngine.Random.Range(Tweakable.Mod.ConsultantReadingMinutesMinimum(), Tweakable.Mod.ConsultantReadingMinutesMaximum() + 1);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, reading on {activity.m_seat.m_state.m_gameDBObject.Entry.DatabaseID} for {minutes.ToString(CultureInfo.InvariantCulture)} minutes");

                    consultant.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitReadIdle, true);
                    activity.m_end = ConsultantActivityHelper.GetNow() + (minutes / 60f);
                    activity.m_phase = Phase.Reading;
                    break;

                case Phase.Reading:
                    if (!walkComponent.IsSittingOn(activity.m_seat))
                    {
                        ConsultantActivityHelper.End(consultant, "seat removed");
                    }
                    else if (ConsultantActivityHelper.GetNow() >= activity.m_end)
                    {
                        ConsultantActivityHelper.AddReadingPoints(consultant);
                        ConsultantActivityHelper.End(consultant, "book read");
                    }
                    break;

                case Phase.Resting:
                    if (!walkComponent.IsSittingOn(activity.m_seat))
                    {
                        ConsultantActivityHelper.End(consultant, "seat removed");
                    }
                    else if (ConsultantActivityHelper.GetNow() >= activity.m_end)
                    {
                        // the message handler randomizes the reduction and logs it
                        consultant.GetComponent<Behavior>().ReceiveMessage(new Message(
                            Messages.REST_REDUCED,
                            activity.m_television ? Tweakable.Mod.OnCallRestingNeedRestTelevision() : Tweakable.Mod.OnCallRestingNeedRestSofa()));
                        ConsultantActivityHelper.End(consultant, "rested");
                    }
                    break;

                case Phase.WritingRecord:
                    if (!walkComponent.IsSittingOn(activity.m_seat))
                    {
                        ConsultantActivityHelper.End(consultant, "seat removed");
                    }
                    else if (ConsultantActivityHelper.GetNow() >= activity.m_end)
                    {
                        SupplyCheckHelper.AddPoints(consultant, activity.m_checkedOptional);
                        ConsultantActivityHelper.End(consultant, "supplies checked");
                    }
                    break;

                default:
                    break;
            }
        }

        /// <summary>
        /// Cancels the activity (without points and need reduction) and releases the used object. Walking is not changed, the consultant was already sent elsewhere,
        /// or he/she will be; the seat is released by standing up.
        /// </summary>
        public static void Cancel(Entity employee)
        {
            Activity activity;
            if (!ConsultantActivityHelper.m_activities.TryGetValue(employee, out activity))
            {
                return;
            }

            ConsultantActivityHelper.m_activities.Remove(employee);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, activity {activity.m_type} cancelled");

            ConsultantActivityHelper.Release(employee, activity);

            if (activity.m_type == ActivityType.SupplyCheck)
            {
                // another nurse can do it
                SupplyCheckHelper.SetNotFinished(activity.m_room);
            }

            if ((activity.m_phase == Phase.WritingRecord) && (!employee.GetComponent<WalkComponent>().IsBusy()))
            {
                employee.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
            }

            if ((activity.m_phase == Phase.Reading) && (!employee.GetComponent<WalkComponent>().IsBusy()))
            {
                // at own desk not looping, animations queued by the next activity wait for its end;
                // on a sofa looping, not looping animation is drawn as standing after loading saved game
                bool atDesk = activity.m_seat == employee.GetComponent<EmployeeComponent>().GetWorkChair();
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitIdle, !atDesk);
            }
        }

        /// <summary>
        /// Continues the activity of idle consultant after loading saved game. When it is not possible and the consultant is not at the desk,
        /// he/she is sent back to it. Lab specialists of on-call rooms are not sent back here: idle away from the desk is normal for them
        /// (next patient, sample or test is selected first), they return in BehaviorLabSpecialistPatch.UpdateStateIdlePrefix.
        /// </summary>
        /// <returns><c>true</c> when the activity continues or the consultant started walking.</returns>
        public static bool ReturnToDesk(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
            UseComponent useComponent = employee.GetComponent<UseComponent>();

            if ((!ConsultantActivityHelper.HasActivities(employeeComponent)) || employee.GetComponent<ProcedureComponent>().IsBusy())
            {
                return false;
            }

            if (ConsultantActivityHelper.TryRestore(employee))
            {
                return true;
            }

            if (walkComponent.IsBusy()
                || useComponent.IsUsing()
                || ConsultantActivityHelper.HasPatient(employee)
                || ConsultantActivityHelper.IsOnCallLabSpecialist(employeeComponent))
            {
                return false;
            }

            TileObject workChair = employeeComponent.GetWorkChair();
            if ((workChair == null) || walkComponent.IsSittingOn(workChair) || ((workChair.User != null) && (workChair.User != employee)))
            {
                return false;
            }

            if (useComponent.m_state.m_reservedObject != null)
            {
                useComponent.Interrupt();
            }

            WorkplaceHelper.ReturnToWorkplace(employee);
            return true;
        }

        /// <summary>
        /// Recognizes the activity of idle employee in a paused game (a game is paused after loading). Nobody is sent anywhere,
        /// this is done by <see cref="ReturnToDesk"/> when the time runs.
        /// </summary>
        public static void RestoreAfterLoading(Entity employee)
        {
            if ((!ConsultantActivityHelper.IsActive(employee))
                && ConsultantActivityHelper.HasActivities(employee.GetComponent<EmployeeComponent>())
                && (!employee.GetComponent<ProcedureComponent>().IsBusy()))
            {
                ConsultantActivityHelper.TryRestore(employee);
            }
        }

        /// <summary>
        /// Recognizes the activity of idle consultant by saved data: reserved or used bookcase, printer or furniture with supplies, sofa or animation of reading.
        /// </summary>
        private static bool TryRestore(Entity consultant)
        {
            EmployeeComponent employeeComponent = consultant.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = consultant.GetComponent<WalkComponent>();
            UseComponent useComponent = consultant.GetComponent<UseComponent>();
            AnimModelComponent animModelComponent = consultant.GetComponent<AnimModelComponent>();

            TileObject reservedObject = useComponent.m_state.m_reservedObject.GetEntity();
            TileObject usedObject = useComponent.IsUsing() ? useComponent.m_state.m_object.GetEntity() : null;
            TileObject tileObject = reservedObject ?? usedObject;
            TileObject targetSeat = walkComponent.m_state.m_objectToSitOn.GetEntity();
            TileObject seat = ProcedureScriptHelper.GetSittingObject(consultant);

            Activity activity = null;

            if (ConsultantActivityHelper.IsInWorkroom(employeeComponent, tileObject)
                && (tileObject.HasTag(Tags.Vanilla.Bookcase) || tileObject.HasTag(Tags.Vanilla.PrinterUse)))
            {
                activity = new Activity()
                {
                    m_type = tileObject.HasTag(Tags.Vanilla.Bookcase) ? ActivityType.Reading : ActivityType.Printing,
                    m_phase = (reservedObject != null) ? Phase.GoingToObject : Phase.UsingObject,
                    m_object = tileObject
                };
            }
            else if (OnCallRoomHelper.IsNurseInNursesStation(employeeComponent)
                && ConsultantActivityHelper.IsInWorkroom(employeeComponent, tileObject)
                && (ConsultantActivityHelper.GetFurnitureIndex(tileObject) >= 0))
            {
                Room room = employeeComponent.m_state.m_homeRoom.GetEntity();
                int furniture = ConsultantActivityHelper.GetFurnitureIndex(tileObject);

                activity = new Activity()
                {
                    m_type = ActivityType.SupplyCheck,
                    m_phase = (reservedObject != null) ? Phase.GoingToObject : Phase.UsingObject,
                    m_object = tileObject,
                    m_room = room,
                    m_furniture = furniture
                };

                // furniture before the current one was already checked
                for (int i = 0; i < furniture; i++)
                {
                    if (MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { SupplyCheckHelper.FurnitureTags[i] }, AccessRights.STAFF, true).Count > 0)
                    {
                        activity.m_checked++;
                        activity.m_checkedOptional += (i > 0) ? 1 : 0;
                    }
                }

                SupplyCheckHelper.SetStarted(employeeComponent);
            }
            else if (walkComponent.IsBusy())
            {
                if (ConsultantActivityHelper.IsInWorkroom(employeeComponent, targetSeat) && ConsultantActivityHelper.IsSofa(targetSeat))
                {
                    // it is not known if the employee who can rest already has a book, he/she just rests
                    activity = new Activity()
                    {
                        m_type = ConsultantActivityHelper.CanRest(employeeComponent) ? ActivityType.Resting : ActivityType.Reading,
                        m_phase = Phase.GoingToSeat,
                        m_seat = targetSeat
                    };
                }
            }
            else if (ConsultantActivityHelper.IsInWorkroom(employeeComponent, seat)
                && (animModelComponent.m_state.m_currentAnimationID == Animations.Vanilla.SitReadIdle))
            {
                // the animation runs from the start of reading
                float elapsedHours = DayTime.Instance.RealTimeSecondsToIngameTimeHours(animModelComponent.m_state.m_animationTime);
                float hours = UnityEngine.Random.Range(Tweakable.Mod.ConsultantReadingMinutesMinimum(), Tweakable.Mod.ConsultantReadingMinutesMaximum() + 1) / 60f;

                activity = new Activity()
                {
                    m_type = ActivityType.Reading,
                    m_phase = Phase.Reading,
                    m_seat = seat,
                    m_end = ConsultantActivityHelper.GetNow() + UnityEngine.Mathf.Max(0f, hours - elapsedHours)
                };
            }
            else if (ConsultantActivityHelper.CanRest(employeeComponent)
                && ConsultantActivityHelper.IsInWorkroom(employeeComponent, seat)
                && ConsultantActivityHelper.IsSofa(seat)
                && (animModelComponent.m_state.m_currentAnimationID == Animations.Vanilla.SitIdle))
            {
                // the time of resting is chosen again, the animation time is not reliable for sitting
                activity = new Activity()
                {
                    m_type = ActivityType.Resting,
                    m_phase = Phase.GoingToSeat,
                    m_seat = seat,
                    m_television = ConsultantActivityHelper.FindTelevision(seat) != null
                };
            }

            if (activity == null)
            {
                return false;
            }

            ConsultantActivityHelper.m_activities[consultant] = activity;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, activity {activity.m_type} continues after loading, {activity.m_phase}");

            return true;
        }

        private static bool IsInWorkroom(EmployeeComponent employeeComponent, TileObject tileObject)
        {
            return (tileObject != null) && (MapScriptInterface.Instance.GetRoomAt(tileObject) == employeeComponent.m_state.m_homeRoom.GetEntity());
        }

        private static bool IsSofa(TileObject tileObject)
        {
            return tileObject.HasTag(Tags.Vanilla.Rest) && tileObject.HasTag(Tags.Vanilla.HospitalizedPatient);
        }

        /// <summary>
        /// Finds the closest free printer in the workroom of the employee.
        /// </summary>
        public static TileObject FindFreePrinter(Entity employee)
        {
            return ConsultantActivityHelper.GetClosest(employee, ConsultantActivityHelper.FindFreeObjects(employee, Tags.Vanilla.PrinterUse));
        }

        /// <summary>
        /// Finds the closest free bookcase in the workroom, a bookshelf only when no bookcase is free.
        /// </summary>
        private static TileObject FindFreeBookcase(Entity employee)
        {
            List<TileObject> bookcases = ConsultantActivityHelper.FindFreeObjects(employee, Tags.Vanilla.Bookcase);

            return ConsultantActivityHelper.GetClosest(employee, bookcases.FindAll(bookcase => !bookcase.HasTag(Tags.Vanilla.Bookshelf)))
                ?? ConsultantActivityHelper.GetClosest(employee, bookcases);
        }

        private static TileObject FindFreeSofa(Entity employee)
        {
            return ConsultantActivityHelper.GetClosest(employee, ConsultantActivityHelper.FindFreeObjects(employee, Tags.Vanilla.Rest, Tags.Vanilla.HospitalizedPatient));
        }

        /// <summary>
        /// Starts resting on the sofa, turns on the TV when there is one in the room.
        /// </summary>
        private static void SitAndRest(Entity employee, Activity activity)
        {
            TileObject television = ConsultantActivityHelper.FindTelevision(activity.m_seat);
            int minutes = UnityEngine.Random.Range(Tweakable.Mod.ConsultantReadingMinutesMinimum(), Tweakable.Mod.ConsultantReadingMinutesMaximum() + 1);

            if ((television != null) && (!television.m_state.m_lightEnabled))
            {
                television.SetLightEnabled(true);
                television.GetComponent<AnimatedObjectComponent>().ForceFrame(1);
                television.PlayStartUseSound();
            }

            employee.GetComponent<SpeechComponent>().SetBubble((television != null) ? Speeches.Vanilla.Television : Speeches.Vanilla.FreeTime, 3f);
            employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitIdle, true);

            activity.m_television = television != null;
            activity.m_end = ConsultantActivityHelper.GetNow() + (minutes / 60f);
            activity.m_phase = Phase.Resting;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, resting for {minutes.ToString(CultureInfo.InvariantCulture)} minutes, TV: {activity.m_television}");
        }

        /// <summary>
        /// Finds the TV in the room of the sofa, which is the closest to the sofa.
        /// </summary>
        private static TileObject FindTelevision(TileObject sofa)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(sofa);
            TileObject result = null;
            float resultDistance = 0f;

            foreach (TileObject television in MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { Tags.Vanilla.Television }, AccessRights.STAFF, true))
            {
                float distance = television.GetDefaultUsePosition().subtract(sofa.GetDefaultUsePosition()).length();

                if ((result == null) || (distance < resultDistance))
                {
                    result = television;
                    resultDistance = distance;
                }
            }

            return result;
        }

        /// <summary>
        /// Turns off the TV after resting, when nobody else sits on a sofa in the room (employees reading a book do not watch TV).
        /// </summary>
        private static void TurnOffTelevision(Entity employee, Activity activity)
        {
            TileObject television = ConsultantActivityHelper.FindTelevision(activity.m_seat);

            if ((television == null) || (!television.m_state.m_lightEnabled))
            {
                return;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(activity.m_seat);

            foreach (TileObject sofa in MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { Tags.Vanilla.Rest, Tags.Vanilla.HospitalizedPatient }, AccessRights.STAFF, true))
            {
                Entity user = sofa.User;
                Activity userActivity;

                if ((user != null)
                    && (user != employee)
                    && (!(ConsultantActivityHelper.m_activities.TryGetValue(user, out userActivity) && (userActivity.m_type == ActivityType.Reading))))
                {
                    return;
                }
            }

            television.SetLightEnabled(false);
            television.GetComponent<AnimatedObjectComponent>().ForceFrame(0);
        }

        private static List<TileObject> FindFreeObjects(Entity employee, params string[] tags)
        {
            Room room = employee.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            return MapScriptInterface.Instance.FindAllObjectWithTags(room, tags, AccessRights.STAFF, true)
                .FindAll(tileObject => (tileObject.User == null) && (tileObject.Owner == null));
        }

        private static TileObject GetClosest(Entity employee, List<TileObject> tileObjects)
        {
            Vector2f position = employee.GetComponent<WalkComponent>().m_state.m_currentPosition;
            TileObject result = null;
            float resultDistance = 0f;

            foreach (TileObject tileObject in tileObjects)
            {
                float distance = tileObject.GetDefaultUsePosition().subtract(position).length();

                if ((result == null) || (distance < resultDistance))
                {
                    result = tileObject;
                    resultDistance = distance;
                }
            }

            return result;
        }

        /// <summary>
        /// Checks if the consultant has to be at the desk: trainee exam (own or as committee member), training selected by the player, fired.
        /// </summary>
        public static bool IsNeededAtDesk(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            return employeeComponent.IsFired()
                || employeeComponent.ShouldGoToTraining()
                || TraineeExamHelper.IsExamScheduled(employee)
                || TraineeExamHelper.IsExamPending(employee)
                || TraineeExamHelper.IsChiefHeld(employee)
                || TraineeExamHelper.IsChiefNeededForExam(employee)
                || TraineeExamHelper.IsCommitteeScheduled(employee);
        }

        private static void GoToObject(Entity consultant, Activity activity, TileObject tileObject)
        {
            if (tileObject == null)
            {
                ConsultantActivityHelper.End(consultant, "no free object");
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, going to {tileObject.m_state.m_gameDBObject.Entry.DatabaseID}");

            activity.m_object = tileObject;
            activity.m_phase = Phase.GoingToObject;

            consultant.GetComponent<UseComponent>().ReserveObject(tileObject);
            consultant.GetComponent<WalkComponent>().SetDestination(tileObject.GetDefaultUsePosition(), tileObject.GetFloorIndex(), MovementType.WALKING);
        }

        /// <summary>
        /// Sends the nurse to the next kind of furniture with supplies, or to own desk to write the record when there is no other.
        /// Furniture which is not in the room or is not free is skipped.
        /// </summary>
        private static void GoToNextSupplies(Entity nurse, Activity activity)
        {
            while (++activity.m_furniture < SupplyCheckHelper.FurnitureTags.Length)
            {
                TileObject tileObject = ConsultantActivityHelper.GetClosest(
                    nurse, ConsultantActivityHelper.FindFreeObjects(nurse, SupplyCheckHelper.FurnitureTags[activity.m_furniture]));

                if (tileObject != null)
                {
                    ConsultantActivityHelper.GoToObject(nurse, activity, tileObject);
                    return;
                }
            }

            // nothing is used anymore, the phase is changed before the possible end
            activity.m_phase = Phase.GoingToSeat;
            activity.m_seat = nurse.GetComponent<EmployeeComponent>().GetWorkChair();

            if ((activity.m_checked == 0) || (activity.m_seat == null) || ((activity.m_seat.User != null) && (activity.m_seat.User != nurse)))
            {
                ConsultantActivityHelper.End(nurse, (activity.m_checked == 0) ? "no accessible furniture" : "no free seat");
                return;
            }

            nurse.GetComponent<WalkComponent>().GoSit(activity.m_seat, MovementType.WALKING);
        }

        private static void StartWritingRecord(Entity nurse, Activity activity)
        {
            AnimModelComponent animModelComponent = nurse.GetComponent<AnimModelComponent>();
            float hours = SupplyCheckHelper.GetWritingHours(nurse);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, writing record for {(hours * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIn, false, true);
            animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIdle, true, false);

            activity.m_end = ConsultantActivityHelper.GetNow() + hours;
            activity.m_phase = Phase.WritingRecord;
        }

        /// <summary>
        /// Gets the index of the kind of furniture with supplies, -1 for other objects.
        /// </summary>
        private static int GetFurnitureIndex(TileObject tileObject)
        {
            return System.Array.FindIndex(SupplyCheckHelper.FurnitureTags, tag => tileObject.HasTag(tag));
        }

        private static void End(Entity consultant, string reason)
        {
            Activity activity = ConsultantActivityHelper.m_activities[consultant];

            ConsultantActivityHelper.m_activities.Remove(consultant);
            ConsultantActivityHelper.m_lastEnds[consultant] = ConsultantActivityHelper.GetNow();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, activity {activity.m_type} ended, {reason}");

            ConsultantActivityHelper.Release(consultant, activity);

            if (activity.m_phase == Phase.Reading)
            {
                consultant.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitIdle, true);
            }
            else if ((activity.m_phase == Phase.WritingRecord) && consultant.GetComponent<WalkComponent>().IsSittingOn(activity.m_seat))
            {
                // the next idle activity waits for the end of the queue
                consultant.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                consultant.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.SitIdle, true, false);
            }

            // the way back does not reset the idle time before own training session
            ConsultantTrainingHelper.KeepIdleTime(consultant, ConsultantActivityHelper.ReturnHours);
            WorkplaceHelper.ReturnToWorkplace(consultant);
        }

        private static void Release(Entity consultant, Activity activity)
        {
            if ((activity.m_phase == Phase.GoingToObject) || (activity.m_phase == Phase.UsingObject))
            {
                UseComponent useComponent = consultant.GetComponent<UseComponent>();

                if ((useComponent.m_state.m_reservedObject != null) || useComponent.IsUsing())
                {
                    useComponent.Interrupt();
                }
            }
            else if ((activity.m_phase == Phase.Resting) && activity.m_television)
            {
                ConsultantActivityHelper.TurnOffTelevision(consultant, activity);
            }
        }

        private static void AddReadingPoints(Entity consultant)
        {
            int points = Tweakable.Mod.ConsultantReadingSkillPoints();

            if (points > 0)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, reading points {points.ToString(CultureInfo.InvariantCulture)}");

                EmployeeComponentPatch.AddTrainingPoints(consultant.GetComponent<EmployeeComponent>(), points);
            }
        }

        private static float GetNow()
        {
            return (DayTime.Instance.GetDay() * 24f) + DayTime.Instance.GetDayTimeHours();
        }

        // time for the way back to the desk
        private const float ReturnHours = 0.5f;
    }
}
