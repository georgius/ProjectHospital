using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Patient waiting in reception until the receptionist finishes the registration (<see cref="ProcedureScriptReceptionRegistration"/>).
    /// The patient stays in <see cref="PatientState.ExaminedAtReception"/> state.
    /// </summary>
    public static class ReceptionRegistrationHelper
    {
        /// <summary>
        /// Checks whether the registration of the patient is not finished yet. When the registration is interrupted, the patient does not wait anymore.
        /// </summary>
        public static bool IsWaitingForRegistration(BehaviorPatient patient)
        {
            return (patient.m_state.m_patientState == PatientState.ExaminedAtReception)
                && ProcedureManager.GetInstance().m_scriptEntities
                    .OfType<ProcedureScriptReceptionRegistration>()
                    .Any(r => (!r.IsIdle()) && (r.GetPatient() == patient.m_entity));
        }

        /// <summary>
        /// Patient sits down in reception, or stands on a free tile when there is no free chair.
        /// </summary>
        public static void UpdateWaiting(BehaviorPatient patient)
        {
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();

            if (walkComponent.IsBusy() || walkComponent.IsSitting() || (patient.m_state.m_reservedWaitingRoomTile != Vector2i.ZERO_VECTOR))
            {
                // already has a place or is going to it
                return;
            }

            Room reception = MapScriptInterface.Instance.GetRoomAt(walkComponent);
            if (reception == null)
            {
                return;
            }

            TileObject chair = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                patient.m_entity, null, walkComponent.GetCurrentTile(), reception, Tags.Vanilla.Sitting, AccessRights.PATIENT, false, null, false);

            if (chair != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, waiting for registration, found place to sit");

                walkComponent.GoSit(chair, MovementType.WALKING);
                return;
            }

            Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(reception, patient.GetAccessRights());
            if (position != Vector2i.ZERO_VECTOR)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, waiting for registration, no chair, standing");

                // the tile is freed by FreeWaitingRoom()
                MapScriptInterface.Instance.ReserveTile(position, patient.m_entity, reception.GetFloorIndex());
                patient.m_state.m_reservedWaitingRoomTile = position;
                walkComponent.SetDestination(position, reception.GetFloorIndex(), MovementType.WALKING);
            }
        }

        /// <summary>
        /// Gets the status of the patient waiting for registration, <c>null</c> for other patients.
        /// </summary>
        public static string GetStatusText(BehaviorPatient patient)
        {
            return ReceptionRegistrationHelper.IsWaitingForRegistration(patient)
                ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_REGISTRATION, new string[0])
                : null;
        }
    }
}
