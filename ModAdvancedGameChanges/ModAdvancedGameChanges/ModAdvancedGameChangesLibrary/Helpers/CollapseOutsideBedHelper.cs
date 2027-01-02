using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Collapse of the hospitalized patient who is not in bed, for now only waiting in the waiting room in radiology. It is solved in the same way as in bed
    /// (<see cref="CollapseHelper.CollapseInBed"/>), only the place of the patient is different. An unconscious patient can not sit in a wheelchair: he/she lies
    /// on the floor until somebody brings a stretcher. A patient who waits on a stretcher is transported on the same one.
    /// </summary>
    /// <remarks>
    /// The patient outside of the bed is marked by <see cref="HospitalizationComponentPersistentData.m_oustideRoom"/>, which is saved by the game.
    /// </remarks>
    public static class CollapseOutsideBedHelper
    {
        // squared distance in tiles between the wheelchair and the place on the floor
        private const int MaximumFloorDistanceSquared = 9;

        /// <summary>
        /// Starts the collapse of the patient waiting in radiology.
        /// </summary>
        /// <returns><c>true</c> when the patient collapsed.</returns>
        public static bool TryToCollapse(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            if (((behaviorPatient.m_state.m_collapseSymptom == null) && (behaviorPatient.m_state.m_collapseProcedure == null))
                || behaviorPatient.m_state.m_fromLevelNoCollapse
                || behaviorPatient.m_state.m_deathTriggered
                || behaviorPatient.m_state.m_sentAway
                || behaviorPatient.m_state.m_sentHome
                || hospitalization.m_state.m_dead
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || (!behaviorPatient.CanCollapse())
                || patient.GetComponent<WalkComponent>().IsBusy()
                || patient.GetComponent<ProcedureComponent>().IsBusy())
            {
                return false;
            }

            if (behaviorPatient.m_state.m_collapseSymptom != null)
            {
                behaviorPatient.SetupCollapseProcedure(false);
            }

            if ((behaviorPatient.m_state.m_collapseProcedure == null) || (!hospitalization.TryToCollapseInBed()))
            {
                return false;
            }

            // the way back to bed is not needed anymore
            PatientOrderHelper.Remove(patient, PatientWork.ExaminationTransport);

            CollapseOutsideBedHelper.LieOnFloor(patient);
            return true;
        }

        /// <summary>
        /// Checks whether the collapsed patient is not in bed.
        /// </summary>
        public static bool IsOutsideBed(HospitalizationComponent hospitalization)
        {
            return (hospitalization.m_state.m_hospitalizationState == HospitalizationState.CollapsingInBed)
                && hospitalization.m_state.m_oustideRoom
                && (!hospitalization.IsInOwnBed());
        }

        /// <summary>
        /// Gets the stretcher on which the collapsed patient outside of the bed already lies, otherwise <c>null</c>.
        /// </summary>
        public static TileObject GetOwnStretcher(HospitalizationComponent hospitalization)
        {
            TileObject vehicle = CollapseOutsideBedHelper.IsOutsideBed(hospitalization)
                ? hospitalization.m_entity.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity()
                : null;

            return ((vehicle != null) && vehicle.HasTag(Tags.Vanilla.StretcherPatient)) ? vehicle : null;
        }

        /// <summary>
        /// Checks whether the employee just took the stretcher on which the collapsed patient lies. Vanilla expects an empty stretcher, which is brought to the patient.
        /// </summary>
        public static bool IsTransportedOnOwnStretcher(StretcherComponent stretcherComponent)
        {
            TileObject stretcher = stretcherComponent.m_state.m_stretcherPatientSide.GetEntity();

            return (stretcher != null)
                && (stretcherComponent.m_state.m_destinationBed.GetEntity() != null)
                && CollapseTransportHelper.IsTransported(stretcherComponent.m_entity.GetComponent<HospitalizationComponent>())
                && (stretcherComponent.m_entity.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity() == stretcher);
        }

        /// <summary>
        /// Gets the place where the employee identifies the reason of the collapse.
        /// </summary>
        public static Vector2f GetExaminingPosition(HospitalizationComponent hospitalization)
        {
            LyingInteractionPositions position;

            return CollapseOutsideBedHelper.FindInteractionPosition(hospitalization, out position)
                ? hospitalization.m_entity.GetComponent<BehaviorPatient>().GetLyingInteractionPosition(position)
                // the employee who brought the patient stood there, so it is accessible
                : hospitalization.m_entity.GetComponent<StretcherComponent>().m_state.m_destination;
        }

        /// <summary>
        /// Gets the direction of the employee who stands at <see cref="GetExaminingPosition"/>.
        /// </summary>
        public static Direction GetExaminingDirection(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            LyingInteractionPositions position;

            return CollapseOutsideBedHelper.FindInteractionPosition(hospitalization, out position)
                ? patient.GetComponent<BehaviorPatient>().GetLyingInteractionOrientation(position)
                : WaitingRoomParkingHelper.GetDirection(
                    patient.GetComponent<StretcherComponent>().m_state.m_destination.ToVector2i(false), patient.GetComponent<WalkComponent>().GetCurrentTile());
        }

        public static bool IsOnFloor(HospitalizationComponent hospitalization)
        {
            return CollapseOutsideBedHelper.IsOutsideBed(hospitalization)
                && (hospitalization.m_entity.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity() == null);
        }

        /// <summary>
        /// The collapse ended without transport (the symptom is not active anymore), the patient continues where he/she was before it.
        /// </summary>
        public static void Recover(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            bool isOnFloor = CollapseOutsideBedHelper.IsOnFloor(hospitalization);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, collapse outside of the bed is over, on floor {isOnFloor}");

            patient.GetComponent<SpeechComponent>().HideBubble();

            if (!isOnFloor)
            {
                // waits in radiology again
                hospitalization.SwitchState(HospitalizationState.BeingTransportedToExamination);
                return;
            }

            // should not happen, nobody treats the patient on the floor
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();

            CollapseOutsideBedHelper.FreeFloor(patient);
            walkComponent.Floor = Hospital.Instance.m_floors[bed.GetFloorIndex()];
            walkComponent.ForceWorldPosition(bed.m_state.m_position.m_x, bed.m_state.m_position.m_y);
            walkComponent.Stop();
            walkComponent.MoveTo(bed, true);
            hospitalization.m_state.m_oustideRoom = false;
            hospitalization.GetCovered(LyingState.COVERED);
            hospitalization.SwitchState(HospitalizationState.InBed);
        }

        /// <summary>
        /// Called when the patient was moved to another stretcher. The previous wheelchair or stretcher is free for other patients.
        /// </summary>
        public static void ReleasePreviousVehicle(Entity patient, TileObject previous, TileObject current)
        {
            if (previous == null)
            {
                CollapseOutsideBedHelper.FreeFloor(patient);
                return;
            }

            if ((previous == current)
                || (!(previous.HasTag(Tags.Vanilla.WheelchairPatient) || previous.HasTag(Tags.Vanilla.StretcherPatient))))
            {
                return;
            }

            CompositeObject composite = previous.m_state.m_compositeParent.GetEntity();

            foreach (TileObject part in (composite == null) ? new TileObject[] { previous } : composite.m_compositeObjectPersistentData.m_parts.Select(p => p.GetEntity()).ToArray())
            {
                part.GetComponent<AnimatedObjectComponent>()?.ForceFrame(StretcherComponent.WHEELCHAIR_STATIC);

                if (part.Owner == patient)
                {
                    part.Owner = null;
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {previous.m_state.m_gameDBObject.Entry.DatabaseID} at {previous.m_state.m_position.m_x}, {previous.m_state.m_position.m_y} is free");

            if ((composite != null) && previous.HasTag(Tags.Vanilla.StretcherPatient))
            {
                // ambulance came with own stretcher, the employee who stayed with the patient returns the previous one
                CollapseIdentificationHelper.GetScript(patient)?.ReturnStretcher(composite.m_compositeObjectPersistentData.m_parts[0].GetEntity(), previous);
            }
        }

        /// <summary>
        /// Moves the patient from the wheelchair to the floor, in the same way as vanilla clinic patients. Without a free place the patient stays in the wheelchair.
        /// </summary>
        private static void LieOnFloor(Entity patient)
        {
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            TileObject wheelchair = walkComponent.m_state.m_objectSittingOn.GetEntity();

            if ((wheelchair == null) || (!wheelchair.HasTag(Tags.Vanilla.WheelchairPatient)))
            {
                return;
            }

            Vector2i wheelchairTile = wheelchair.m_state.m_position;
            int floorIndex = wheelchair.GetFloorIndex();
            Vector2i tile = MapScriptInterface.Instance.FindClosestTileWithFree3x3Area(wheelchairTile, floorIndex);

            if ((tile == Vector2i.ZERO_VECTOR)
                || ((tile - wheelchairTile).LengthSquared() > MaximumFloorDistanceSquared)
                || (MapScriptInterface.Instance.GetRoomAt(tile, floorIndex) != MapScriptInterface.Instance.GetRoomAt(wheelchairTile, floorIndex)))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, no free place on the floor, stays in the wheelchair until somebody brings a stretcher");
                return;
            }

            if (wheelchair.User == patient)
            {
                wheelchair.User = null;
            }

            walkComponent.m_state.m_objectSittingOn = null;
            CollapseOutsideBedHelper.ReleasePreviousVehicle(patient, wheelchair, null);

            walkComponent.ForceWorldPosition(tile.m_x, tile.m_y);
            walkComponent.Stop();
            walkComponent.m_state.m_lying = true;
            MapScriptInterface.Instance.ReserveTile(tile, patient, floorIndex);

            AnimModelComponent animModelComponent = patient.GetComponent<AnimModelComponent>();
            animModelComponent.SetDirection(Direction.LyingNE + UnityEngine.Random.Range(0, 3));
            animModelComponent.PlayLyingAnimation(Animations.Vanilla.LieCollapsedIdle, true);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, lies on the floor at {tile.m_x}, {tile.m_y}, {animModelComponent.m_state.m_direction}, wheelchair at {wheelchairTile.m_x}, {wheelchairTile.m_y}");
        }

        private static void FreeFloor(Entity patient)
        {
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            Vector2i tile = walkComponent.m_state.m_destination.ToVector2i(false);

            if (walkComponent.m_state.m_lying && (MapScriptInterface.Instance.GetTileReservedBy(tile, walkComponent.GetFloorIndex()) == patient))
            {
                MapScriptInterface.Instance.FreeTile(tile, walkComponent.GetFloorIndex());
            }
        }

        private static bool FindInteractionPosition(HospitalizationComponent hospitalization, out LyingInteractionPositions position)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            int floorIndex = walkComponent.GetFloorIndex();
            Floor floor = Hospital.Instance.m_floors[floorIndex];
            Room room = MapScriptInterface.Instance.GetRoomAt(walkComponent);

            LyingInteractionPositions[] positions = CollapseOutsideBedHelper.IsOnFloor(hospitalization)
                ? new LyingInteractionPositions[] { LyingInteractionPositions.COLLAPSED_LEFT, LyingInteractionPositions.HEAD }
                : new LyingInteractionPositions[] { LyingInteractionPositions.RIGHT, LyingInteractionPositions.LEFT };

            foreach (LyingInteractionPositions candidate in positions)
            {
                Vector2f place = behaviorPatient.GetLyingInteractionPosition(candidate);
                // same rounding as in WalkComponent.GetCurrentTile
                Vector2i tile = new Vector2i((int)(place.m_x + 0.5f), (int)(place.m_y + 0.5f));

                if ((room != null)
                    && room.IsPositionInRoom(tile)
                    && (floor.m_tileObjects[tile.m_x, tile.m_y].m_centerObject == null))
                {
                    position = candidate;
                    return true;
                }
            }

            position = LyingInteractionPositions.RIGHT;
            return false;
        }
    }
}
