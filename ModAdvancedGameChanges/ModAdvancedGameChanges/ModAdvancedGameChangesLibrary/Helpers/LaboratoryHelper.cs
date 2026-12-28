using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Lab tests: which tests can be ordered now. Lab specialists are based in the laboratory on-call room
    /// (<see cref="DepartmentLaboratoriesHelper.MoveLabSpecialistsToOnCallRoom"/>), so vanilla availability
    /// (lab specialist working in the laboratory) can not be used.
    /// </summary>
    public static class LaboratoryHelper
    {
        /// <summary>
        /// Time in hours between sampling and collecting of the sample (10 minutes, same as in vanilla).
        /// </summary>
        private const float CollectionDelayHours = 0.1666f;

        /// <summary>
        /// Checks whether the procedure is a lab test done in medical laboratories (not taking of the sample).
        /// </summary>
        public static bool IsLabTest(GameDBProcedure procedure)
        {
            return (procedure != null)
                && (procedure.RequiredStatLabQualificationRef != null)
                && (procedure.RequiredRoomTags != null)
                && (procedure.FallbackLabDepartmentRef != null)
                && (procedure.FallbackLabDepartmentRef.Entry == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories));
        }

        /// <summary>
        /// Gets the lab test of the examination, <c>null</c> when the examination does not need any test in medical laboratories.
        /// </summary>
        public static GameDBProcedure GetLabTest(GameDBExamination examination)
        {
            GameDBProcedure labTest = examination?.LabTestingExaminationRef?.Entry?.Procedure;

            return LaboratoryHelper.IsLabTest(labTest) ? labTest : null;
        }

        /// <summary>
        /// Checks whether any medical laboratories can do the test now: the department is not closed, has all required rooms
        /// and a valid laboratory for the test. Lab specialists are not checked, the sample waits for them.
        /// </summary>
        public static bool CanPerformLabTest(GameDBProcedure labTest)
        {
            GameDBDepartment medicalLaboratories = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories);

            return LaboratoryHelper.IsLabTest(labTest)
                && Hospital.Instance.m_departments.Any(d => (d.GetDepartmentType() == medicalLaboratories)
                    && (!d.IsClosed())
                    && d.m_departmentPersistentData.m_roomsValid
                    && (MapScriptInterface.Instance.FindValidRoomWithTags(labTest.RequiredRoomTags, d) != null));
        }

        /// <summary>
        /// Checks whether the employee works in on-call room of medical laboratories.
        /// </summary>
        public static bool IsLaboratorySpecialist(BehaviorLabSpecialist labSpecialist)
        {
            GameDBRoomType homeRoomType = labSpecialist.GetComponent<EmployeeComponent>().GetHomeRoomType();

            return (homeRoomType != null)
                && (homeRoomType == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Mod.LaboratoryOnCallRoom));
        }

        /// <summary>
        /// Finds the first sample waiting in a cabinet which the lab specialist should collect now. All samples of the hospital are in one
        /// queue without assigned laboratory, ordered by priority of the patient and then by time of sampling.
        /// </summary>
        public static LabProcedure FindWaitingSample(BehaviorLabSpecialist labSpecialist)
        {
            foreach (LabProcedure labProcedure in LaboratoryHelper.OrderByPriority(LabProcedureManager.Instance.m_labProcedures))
            {
                if (LaboratoryHelper.CanCollectSample(labSpecialist, labProcedure)
                    && LaboratoryHelper.IsReadyForCollection(labProcedure)
                    && (LaboratoryHelper.GetCarriedSamples(labProcedure).Count == 0)
                    && (!LaboratoryHelper.IsBetterCollectorFree(labSpecialist, labProcedure)))
                {
                    return labProcedure;
                }
            }

            return null;
        }

        /// <summary>
        /// Checks whether the sample is in the cabinet long enough. Vanilla <see cref="LabProcedure.IsIdle"/> also requires a cabinet
        /// without user and owner, but the owner is the script of the whole examination. Sharing of the cabinet is handled by <see cref="CabinetHelper"/>.
        /// </summary>
        private static bool IsReadyForCollection(LabProcedure sample)
        {
            return sample.m_state.m_timeInState > DayTime.Instance.IngameTimeHoursToRealTimeSeconds(LaboratoryHelper.CollectionDelayHours);
        }

        /// <summary>
        /// Orders samples by priority of the patient, then by time of sampling.
        /// </summary>
        public static IEnumerable<LabProcedure> OrderByPriority(IEnumerable<LabProcedure> samples)
        {
            // the original order is by time of sampling, OrderByDescending keeps it for the same priority
            return samples.OrderByDescending(lp => LaboratoryHelper.GetPriority(lp));
        }

        /// <summary>
        /// Gets priority of the patient, same as in the queue of waiting room (see RoomPatch.SortQueuePrefix).
        /// </summary>
        private static int GetPriority(LabProcedure sample)
        {
            BehaviorPatient patient = sample.m_state.m_patient.GetEntity()?.GetComponent<BehaviorPatient>();

            if (patient == null)
            {
                return int.MinValue;
            }

            if (patient.m_state.m_codeBlue)
            {
                return int.MaxValue;
            }

            // unknown priority is the same as low priority
            return (int)((patient.m_state.m_priority == SymptomHazard.Unknown) ? SymptomHazard.Low : patient.m_state.m_priority);
        }

        public static string GetPriorityText(LabProcedure sample)
        {
            int priority = LaboratoryHelper.GetPriority(sample);

            switch (priority)
            {
                case int.MinValue:
                    return "NULL";
                case int.MaxValue:
                    return "collapsed";
                default:
                    return ((SymptomHazard)priority).ToString();
            }
        }

        /// <summary>
        /// Takes all other samples the lab specialist can collect in the room with the sample, they are carried together with the sample.
        /// </summary>
        public static void TakeSamplesInRoom(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            TileObject cabinet = sample.m_state.m_usedEquipment.GetEntity();
            Room room = MapScriptInterface.Instance.GetRoomAt(cabinet);

            foreach (LabProcedure labProcedure in LabProcedureManager.Instance.m_labProcedures)
            {
                if (LaboratoryHelper.CanCollectSample(labSpecialist, labProcedure)
                    && ((labProcedure.m_state.m_usedEquipment.GetEntity() == cabinet)
                        || ((room != null) && (MapScriptInterface.Instance.GetRoomAt(labProcedure.m_state.m_usedEquipment.GetEntity()) == room))))
                {
                    // samples carried together have the same cabinet, see GetCarriedSamples
                    labProcedure.m_state.m_usedEquipment = cabinet;
                    labProcedure.m_state.m_statLab = null;
                    labProcedure.SwitchState(LabProcedureState.SampleBeingDelivered);
                }
            }
        }

        /// <summary>
        /// Gets samples carried together with the sample (including it): being delivered from the same cabinet.
        /// Nobody else goes to the cabinet until they are delivered. The sample itself can be already finished (the patient is gone).
        /// </summary>
        public static List<LabProcedure> GetCarriedSamples(LabProcedure sample)
        {
            return LabProcedureManager.Instance.m_labProcedures
                .Where(lp => (lp.m_state.m_labProcedureState == LabProcedureState.SampleBeingDelivered)
                    && lp.m_state.m_usedEquipment.m_entityID.Equals(sample.m_state.m_usedEquipment.m_entityID)
                    && (LaboratoryHelper.GetLabTest(lp.m_state.m_examination.Entry) != null))
                .ToList();
        }

        private static bool CanCollectSample(BehaviorLabSpecialist labSpecialist, LabProcedure labProcedure)
        {
            GameDBProcedure labTest = LaboratoryHelper.GetLabTest(labProcedure.m_state.m_examination.Entry);

            return (labProcedure.m_state.m_labProcedureState == LabProcedureState.SamplingFinished)
                && (labTest != null)
                && (labProcedure.m_state.m_patient.GetEntity() != null)
                && (!LaboratoryHelper.IsPatientGone(labProcedure.m_state.m_patient.GetEntity().GetComponent<BehaviorPatient>()))
                && (labProcedure.m_state.m_usedEquipment.GetEntity() != null)
                && LaboratoryHelper.IsQualified(labSpecialist, labProcedure)
                && (LaboratoryHelper.SelectLaboratory(labTest, labSpecialist.GetDepartment(), labProcedure.m_state.m_usedEquipment.GetEntity()) != null);
        }

        public static bool IsQualified(BehaviorLabSpecialist labSpecialist, LabProcedure labProcedure)
        {
            EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();

            return employeeComponent.HasSkill(LaboratoryHelper.GetLabTest(labProcedure.m_state.m_examination.Entry).RequiredStatLabQualificationRef.Entry)
                && employeeComponent.HasRole(LaboratoryHelper.GetRequiredRole(labProcedure));
        }

        /// <summary>
        /// Checks whether other free lab specialist of the department should collect the sample:
        /// with lower advanced biochemistry skill, or lower biochemistry skill when the advanced one is equal.
        /// </summary>
        private static bool IsBetterCollectorFree(BehaviorLabSpecialist labSpecialist, LabProcedure labProcedure)
        {
            return labSpecialist.GetDepartment().m_departmentPersistentData.m_labSpecialists
                .Select(ls => ls.GetEntity()?.GetComponent<BehaviorLabSpecialist>())
                .Any(ls => (ls != null)
                    && (ls != labSpecialist)
                    && LaboratoryHelper.IsFreeForSamples(ls)
                    && LaboratoryHelper.IsQualified(ls, labProcedure)
                    && (LaboratoryHelper.CompareBiochemistry(ls, labSpecialist) < 0));
        }

        /// <summary>
        /// Selects free lab specialist of the department for testing of the sample: with the highest advanced biochemistry skill,
        /// then the highest biochemistry skill, random one when there are more of them. The first lab specialist is always free and qualified.
        /// </summary>
        public static BehaviorLabSpecialist SelectTester(BehaviorLabSpecialist labSpecialist, LabProcedure labProcedure)
        {
            List<BehaviorLabSpecialist> testers = new List<BehaviorLabSpecialist> { labSpecialist };

            testers.AddRange(labSpecialist.GetDepartment().m_departmentPersistentData.m_labSpecialists
                .Select(ls => ls.GetEntity()?.GetComponent<BehaviorLabSpecialist>())
                .Where(ls => (ls != null)
                    && (ls != labSpecialist)
                    && LaboratoryHelper.IsFreeForSamples(ls)
                    && (!NeedsHelper.HasCriticalNeedOrBreak(ls.m_entity))
                    && LaboratoryHelper.IsQualified(ls, labProcedure)
                    && LabTestingHelper.HasNextStepSkill(ls, labProcedure)));

            List<BehaviorLabSpecialist> bestTesters = testers
                .Where(ls => testers.All(other => LaboratoryHelper.CompareBiochemistry(ls, other) >= 0))
                .ToList();

            return bestTesters[UnityEngine.Random.Range(0, bestTesters.Count)];
        }

        /// <summary>
        /// Shows icon of the lab test above the lab specialist.
        /// </summary>
        public static void ShowTestBubble(BehaviorLabSpecialist labSpecialist, LabProcedure labProcedure)
        {
            GameDBExamination labTest = labProcedure.m_state.m_examination.Entry.LabTestingExaminationRef.Entry;

            if (labTest.CustomIconBigAssetRef != null)
            {
                labSpecialist.GetComponent<SpeechComponent>().SetBubble("BUBBLE_EMPTY", labTest.CustomIconBigAssetRef.XmlID, 4f);
            }
            else
            {
                labSpecialist.GetComponent<SpeechComponent>().SetBubble("BUBBLE_EMPTY", labTest.IconIndex, 4f);
            }
        }

        private static bool IsFreeForSamples(BehaviorLabSpecialist labSpecialist)
        {
            EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();

            return (labSpecialist.m_state.m_labSpecialistState == LabSpecialistState.Idle)
                && LaboratoryHelper.IsLaboratorySpecialist(labSpecialist)
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (!employeeComponent.IsFired())
                && (!labSpecialist.GetReserved())
                && (!labSpecialist.GetComponent<ProcedureComponent>().IsBusy())
                && (!labSpecialist.GetComponent<WalkComponent>().IsBusy());
        }

        private static int CompareBiochemistry(BehaviorLabSpecialist first, BehaviorLabSpecialist second)
        {
            int result = LaboratoryHelper.GetSkillLevel(first, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY)
                .CompareTo(LaboratoryHelper.GetSkillLevel(second, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY));

            return (result != 0)
                ? result
                : LaboratoryHelper.GetSkillLevel(first, Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION)
                    .CompareTo(LaboratoryHelper.GetSkillLevel(second, Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION));
        }

        public static float GetSkillLevel(BehaviorLabSpecialist labSpecialist, string skill)
        {
            EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();

            return employeeComponent.HasSkill(skill) ? employeeComponent.GetSkillLevel(skill) : 0f;
        }

        /// <summary>
        /// Selects valid laboratory of the department for the test: the one with the fewest unfinished samples,
        /// the closest one to the cabinet with the sample when there are more of them.
        /// </summary>
        public static Room SelectLaboratory(GameDBProcedure labTest, Department department, TileObject cabinet)
        {
            if ((department == null) || department.IsClosed() || (!department.m_departmentPersistentData.m_roomsValid))
            {
                return null;
            }

            return department.m_departmentPersistentData.m_rooms
                .Select(r => r.GetEntity())
                .Where(r => LaboratoryHelper.IsLaboratoryForTest(r, labTest))
                .OrderBy(r => LaboratoryHelper.GetUnfinishedSamplesCount(r))
                .ThenBy(r => LaboratoryHelper.GetDistance(r, cabinet))
                .FirstOrDefault();
        }

        public static bool IsLaboratoryForTest(Room room, GameDBProcedure labTest)
        {
            return (room != null)
                && ((room.m_roomPersistentData.m_valid == RoomValidity.OK) || (room.m_roomPersistentData.m_valid == RoomValidity.MISSING_STAFF))
                && labTest.RequiredRoomTags.Any(t => room.m_roomPersistentData.m_roomType.Entry.HasTag(t));
        }

        /// <summary>
        /// Gets count of samples which are in the laboratory or on the way to it and their test is not finished.
        /// </summary>
        public static int GetUnfinishedSamplesCount(Room laboratory)
        {
            return LabProcedureManager.Instance.m_labProcedures.Count(lp => (lp.m_state.m_statLab.GetEntity() == laboratory)
                && (lp.m_state.m_labProcedureState != LabProcedureState.SamplingFinished)
                && (lp.m_state.m_labProcedureState != LabProcedureState.ResultsReady)
                && (lp.m_state.m_labProcedureState != LabProcedureState.Finished));
        }

        /// <summary>
        /// Checks whether the patient died or was transferred to other hospital, samples of such patient are discarded.
        /// Patient who just left can return for the results.
        /// </summary>
        public static bool IsPatientGone(BehaviorPatient patient)
        {
            switch (patient.GetComponent<HospitalizationComponent>().m_state.m_hospitalizationState)
            {
                case HospitalizationState.Dead:
                case HospitalizationState.TransportedAway:
                case HospitalizationState.AlmostDeadTransportedAway:
                    return true;
                default:
                    return (patient.m_state.m_patientState == PatientState.Dead)
                        || ((patient.m_state.m_patientState == PatientState.Left) && patient.m_state.m_sentAway);
            }
        }

        private static GameDBEmployeeRole GetRequiredRole(LabProcedure labProcedure)
        {
            return Database.Instance.GetEntry<GameDBEmployeeRole>(
                labProcedure.m_state.m_patient.GetEntity().GetComponent<HospitalizationComponent>().IsHospitalized()
                    ? EmployeeRoles.Vanilla.LabSpecialistHospitalizedPatients
                    : EmployeeRoles.Vanilla.LabSpecialistClinicPatients);
        }

        private static int GetDistance(Room room, TileObject tileObject)
        {
            if (tileObject == null)
            {
                // the cabinet was removed
                return 0;
            }

            // other floor is always further than any room on the same floor
            const int FloorDistance = 1000;

            Vector2i bottom = room.m_roomPersistentData.m_positionBottom;
            Vector2i top = room.m_roomPersistentData.m_positionTop;
            Vector2i position = tileObject.m_state.m_position;

            return (FloorDistance * Mathf.Abs(room.GetFloorIndex() - tileObject.GetFloorIndex()))
                + Mathf.Abs(((bottom.m_x + top.m_x) / 2) - position.m_x)
                + Mathf.Abs(((bottom.m_y + top.m_y) / 2) - position.m_y);
        }
    }
}
