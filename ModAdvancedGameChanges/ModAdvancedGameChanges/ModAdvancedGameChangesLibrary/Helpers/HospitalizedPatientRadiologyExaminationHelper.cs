using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Radiology examination of a hospitalized patient, who was brought to the examination room in a wheelchair or on a stretcher (<see cref="HospitalizedPatientRadiologyCallHelper"/>).
    /// The patient is moved to the examination table, the vehicle stays parked next to it, and after the examination the patient is moved back to the same vehicle.
    /// </summary>
    /// <remarks>
    /// The patient is in <see cref="HospitalizationState.BeingExamined"/> during the examination. The parked vehicle is kept in the patient side of the stretcher component,
    /// the destination of the transport stays the place of the vehicle (both saved by the game).
    /// </remarks>
    public static class HospitalizedPatientRadiologyExaminationHelper
    {
        // frames of stretcher, see StretcherComponent.UpdateStateWaitingOnStretcherToBeCovered
        private const int StretcherEmpty = 0;
        private const int StretcherCovered = 1;
        private const int StretcherBiohazard = 3;

        /// <summary>
        /// Checks whether the patient is on the examination table in radiology and his/her vehicle waits in the room.
        /// </summary>
        public static bool IsOnTable(Entity patient)
        {
            StretcherComponentPersistentData state = patient.GetComponent<StretcherComponent>()?.m_state;

            return (state != null)
                && (state.m_stretcherState == StretcherComponentState.Idle)
                && (state.m_stretcherUse == StretcherUse.LEAVE_STRETCHER)
                && (state.m_destinationBed == null)
                && (state.m_stretcherPatientSide.GetEntity() != null)
                && (patient.GetComponent<HospitalizationComponent>()?.m_state.m_hospitalizationState == HospitalizationState.BeingExamined);
        }

        /// <summary>
        /// Starts the examination for which the lab specialist is reserved and moves the patient to the examination table.
        /// </summary>
        /// <returns><c>false</c> when the examination can not start (e.g. used equipment), the patient stays in the vehicle.</returns>
        public static bool TryToStart(HospitalizationComponent hospitalization, Entity labSpecialist, Room room)
        {
            Entity patient = hospitalization.m_entity;
            TileObject vehicle = patient.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity();

            if ((vehicle == null) || (!RadiologyExaminationHelper.StartExamination(patient.GetComponent<BehaviorPatient>(), labSpecialist, room)))
            {
                return false;
            }

            ProcedureScript script = patient.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity();

            // place of the patient is always the first equipment
            TileObject equipment = script.GetEquipment(0);
            TileObject table = equipment?.GetPartWithTag(Tags.Vanilla.TransportPoint) ?? equipment;

            patient.GetComponent<StretcherComponent>().m_state.m_stretcherPatientSide = vehicle;

            if (table != null)
            {
                HospitalizedPatientRadiologyExaminationHelper.MoveToTable(patient, vehicle, table);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, moved from {vehicle.m_state.m_gameDBObject.Entry.DatabaseID} at {vehicle.m_state.m_position.m_x}, {vehicle.m_state.m_position.m_y} to {table?.m_state.m_gameDBObject.Entry.DatabaseID.ToString() ?? "NULL"} at {table?.m_state.m_position.m_x}, {table?.m_state.m_position.m_y}, script state {script.m_stateData.m_state}");

            hospitalization.SwitchState(HospitalizationState.BeingExamined);
            return true;
        }

        /// <summary>
        /// Moves the patient back to the vehicle when the examination is finished. The patient then waits in the examination room, same as before the examination.
        /// </summary>
        /// <returns><c>true</c> when the patient was moved.</returns>
        public static bool TryToFinish(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;

            if (!HospitalizedPatientRadiologyExaminationHelper.IsOnTable(patient) || patient.GetComponent<ProcedureComponent>().IsBusy())
            {
                return false;
            }

            StretcherComponent stretcherComponent = patient.GetComponent<StretcherComponent>();
            TileObject vehicle = stretcherComponent.m_state.m_stretcherPatientSide.GetEntity();

            HospitalizedPatientRadiologyExaminationHelper.MoveToVehicle(patient, stretcherComponent, vehicle);
            stretcherComponent.m_state.m_stretcherPatientSide = null;

            HospitalizedPatientExaminationHelper.LogFinished(hospitalization);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, moved back to {vehicle.m_state.m_gameDBObject.Entry.DatabaseID} at {vehicle.m_state.m_position.m_x}, {vehicle.m_state.m_position.m_y}, owned: {vehicle.Owner == patient}");

            hospitalization.SwitchState(HospitalizationState.BeingTransportedToExamination);
            return true;
        }

        private static void MoveToTable(Entity patient, TileObject vehicle, TileObject table)
        {
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            AnimModelComponent animModelComponent = patient.GetComponent<AnimModelComponent>();

            HospitalizedPatientRadiologyExaminationHelper.SetFrame(
                vehicle, vehicle.HasTag(Tags.Vanilla.WheelchairPatient) ? StretcherComponent.WHEELCHAIR_STATIC : StretcherEmpty);

            // position and direction on the table are set by WalkComponent.PostUpdate
            animModelComponent.SetDirection(Pathfinder.GetLyingDirection(animModelComponent.m_state.m_direction));
            walkComponent.MoveTo(table, true);
            walkComponent.m_state.m_lying = true;
            animModelComponent.PlayLyingAnimation(Animations.Vanilla.LieBedIdle, patient.GetComponent<BehaviorPatient>().GetLyingAnimationSuffix(), true);

            HospitalizedPatientRadiologyExaminationHelper.PlaySound(patient);
        }

        private static void MoveToVehicle(Entity patient, StretcherComponent stretcherComponent, TileObject vehicle)
        {
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            AnimModelComponent animModelComponent = patient.GetComponent<AnimModelComponent>();

            // the same steps as in vanilla StretcherComponent.UpdateStateMovingToStretcher and UpdateStateWaitingOnStretcherToBeCovered
            stretcherComponent.MoveToStretcher(vehicle);

            if (vehicle.HasTag(Tags.Vanilla.WheelchairPatient))
            {
                animModelComponent.SetDirection(Pathfinder.GetStandingDirection(animModelComponent.m_state.m_direction));
                patient.GetComponent<WalkComponent>().m_state.m_lying = false;
                animModelComponent.PlayAnimation(Animations.Vanilla.SitWheelchairIdle, true);
                HospitalizedPatientRadiologyExaminationHelper.SetFrame(vehicle, StretcherComponent.WHEELCHAIR_MOVING_PATIENT);
            }
            else if (behaviorPatient.m_state.m_medicalCondition.IsInfectious())
            {
                animModelComponent.PlayLyingAnimation(Animations.Vanilla.LieHidden, true);
                HospitalizedPatientRadiologyExaminationHelper.SetFrame(vehicle, StretcherBiohazard);
            }
            else
            {
                animModelComponent.PlayLyingAnimation(
                    vehicle.HasTag(Tags.Vanilla.StretcherPatientX) ? Animations.Vanilla.LieStretcherXIdleHead : Animations.Vanilla.LieStretcherIdleHead,
                    behaviorPatient.GetLyingAnimationSuffix(), true);
                HospitalizedPatientRadiologyExaminationHelper.SetFrame(vehicle, StretcherCovered);
            }

            HospitalizedPatientRadiologyExaminationHelper.PlaySound(patient);
        }

        /// <summary>
        /// Sets the picture of the wheelchair or of both parts of the stretcher.
        /// </summary>
        private static void SetFrame(TileObject vehicle, int frame)
        {
            CompositeObject parent = vehicle.m_state.m_compositeParent.GetEntity();
            IEnumerable<TileObject> parts = (parent != null)
                ? parent.m_compositeObjectPersistentData.m_parts.Select(p => p.GetEntity())
                : new TileObject[] { vehicle };

            foreach (TileObject part in parts.Where(p => p != null))
            {
                part.GetComponent<AnimatedObjectComponent>()?.ForceFrame(frame);
            }
        }

        private static void PlaySound(Entity patient)
        {
            patient.GetComponent<SoundSourceComponent>().PlaySoundEvent(Sounds.Vanilla.GetOnBed, SoundEventCategory.SFX, 1f, 3f, true, false);
        }
    }
}
