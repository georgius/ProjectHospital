using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Cabinets, fridges and laboratory equipment with lab samples in build mode: they can not be deleted, samples in moved ones are kept.
    /// Sample whose storage disappeared in other way is lost and its examination can be done again.
    /// </summary>
    /// <remarks>
    /// The game removes a moved object from the map and creates a new one when it is placed (also when moving is cancelled or undone).
    /// The simulation does not run in build mode, so everything what depends on the new place is done in <see cref="Update"/>, after leaving it.
    /// </remarks>
    public static class SampleStorageHelper
    {
        /// <summary>
        /// Objects held by the player, including attached ones, which are not placed yet.
        /// </summary>
        private static readonly List<TileObject> m_heldObjects = new List<TileObject>();

        /// <summary>
        /// Original positions of objects placed by moving, for undo.
        /// </summary>
        private static readonly Dictionary<TileObject, Vector2i> m_originalPositions = new Dictionary<TileObject, Vector2i>();

        /// <summary>
        /// Samples in moved objects, checked when the simulation continues.
        /// </summary>
        private static readonly HashSet<LabProcedure> m_movedSamples = new HashSet<LabProcedure>();

        /// <summary>
        /// Samples and their storages before undo, <c>null</c> when undo is not running.
        /// </summary>
        private static Dictionary<LabProcedure, TileObject> m_storagesBeforeUndo;

        /// <summary>
        /// Objects created by undo.
        /// </summary>
        private static readonly List<TileObject> m_objectsCreatedByUndo = new List<TileObject>();

        public static bool HasSample(TileObject tileObject)
        {
            return (tileObject != null) && SampleStorageHelper.GetSamples(tileObject).Any();
        }

        public static bool HasSample(CompositeObject compositeObject)
        {
            return compositeObject.m_compositeObjectPersistentData.m_parts
                .Select(p => p.GetEntity())
                .Any(p => (p != null)
                    && (SampleStorageHelper.HasSample(p) || SampleStorageHelper.HasSample(p.m_state.m_attachment.GetEntity())));
        }

        /// <summary>
        /// Checks whether removing of an object from the map is a part of moving or undo, not deleting.
        /// </summary>
        public static bool IsMovingOrUndo()
        {
            if (SampleStorageHelper.m_storagesBeforeUndo != null)
            {
                return true;
            }

            switch (MapEditorController.sm_instance.m_mapEditorState)
            {
                case MapEditorState.None:
                case MapEditorState.MovingObject:
                case MapEditorState.MovingCompositeObject:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsHoldingSample()
        {
            return SampleStorageHelper.m_heldObjects.Any(o => SampleStorageHelper.HasSample(o));
        }

        /// <summary>
        /// The player picked up objects.
        /// </summary>
        public static void OnPickedUp(IEnumerable<TileObject> tileObjects)
        {
            SampleStorageHelper.m_heldObjects.Clear();
            SampleStorageHelper.m_originalPositions.Clear();
            SampleStorageHelper.m_heldObjects.AddRange(tileObjects.Where(o => o != null));
        }

        /// <summary>
        /// Moving is finished or cancelled.
        /// </summary>
        public static void OnMoveFinished()
        {
            SampleStorageHelper.m_heldObjects.Clear();
        }

        /// <summary>
        /// New object was created on the map. When it replaces a held object, it gets its samples.
        /// </summary>
        public static void OnObjectCreated(TileObject tileObject)
        {
            if (tileObject == null)
            {
                return;
            }

            if (SampleStorageHelper.m_storagesBeforeUndo != null)
            {
                SampleStorageHelper.m_objectsCreatedByUndo.Add(tileObject);
            }

            // parts of composite objects are created in the same order as they were picked up
            TileObject heldObject = SampleStorageHelper.m_heldObjects.FirstOrDefault(o => SampleStorageHelper.IsSameType(o, tileObject));

            if (heldObject != null)
            {
                SampleStorageHelper.m_heldObjects.Remove(heldObject);
                SampleStorageHelper.m_originalPositions[tileObject] = heldObject.m_state.m_position;
                SampleStorageHelper.MoveSamples(SampleStorageHelper.GetSamples(heldObject).ToList(), heldObject, tileObject);
            }
        }

        public static void OnUndoStarted()
        {
            SampleStorageHelper.m_objectsCreatedByUndo.Clear();
            SampleStorageHelper.m_storagesBeforeUndo = LabProcedureManager.Instance.m_labProcedures
                .Where(lp => SampleStorageHelper.IsUnfinished(lp) && (lp.m_state.m_usedEquipment.GetEntity() != null))
                .ToDictionary(lp => lp, lp => lp.m_state.m_usedEquipment.GetEntity());
        }

        /// <summary>
        /// Undo removed the moved object and created a new one at the original place, samples are returned to it.
        /// </summary>
        public static void OnUndoFinished()
        {
            Dictionary<LabProcedure, TileObject> storages = SampleStorageHelper.m_storagesBeforeUndo;
            SampleStorageHelper.m_storagesBeforeUndo = null;

            if (storages == null)
            {
                return;
            }

            foreach (IGrouping<TileObject, LabProcedure> samples in storages
                // samples of a held object were already moved
                .Where(s => (s.Key.m_state.m_usedEquipment.m_entityID == s.Value.GetEntityID()) && (!SampleStorageHelper.IsOnMap(s.Value)))
                .GroupBy(s => s.Value, s => s.Key)
                .ToList())
            {
                Vector2i position;

                if (!SampleStorageHelper.m_originalPositions.TryGetValue(samples.Key, out position))
                {
                    position = samples.Key.m_state.m_position;
                }

                TileObject restoredObject = SampleStorageHelper.m_objectsCreatedByUndo
                    .Where(o => SampleStorageHelper.IsSameType(o, samples.Key))
                    .OrderBy(o => (o.m_state.m_position == position) ? 0 : 1)
                    .FirstOrDefault();

                if (restoredObject != null)
                {
                    SampleStorageHelper.m_objectsCreatedByUndo.Remove(restoredObject);
                    SampleStorageHelper.MoveSamples(samples.ToList(), samples.Key, restoredObject);
                }
            }

            SampleStorageHelper.m_objectsCreatedByUndo.Clear();
        }

        /// <summary>
        /// Checks samples when the simulation runs (not in build mode).
        /// </summary>
        public static void Update()
        {
            if (SampleStorageHelper.m_movedSamples.Count > 0)
            {
                foreach (LabProcedure sample in LabProcedureManager.Instance.m_labProcedures.Where(lp => SampleStorageHelper.m_movedSamples.Contains(lp)))
                {
                    SampleStorageHelper.CheckLaboratory(sample);
                }

                SampleStorageHelper.RedirectLabSpecialists();
                SampleStorageHelper.m_movedSamples.Clear();
            }

            foreach (LabProcedure sample in LabProcedureManager.Instance.m_labProcedures)
            {
                if (SampleStorageHelper.IsStorageMissing(sample))
                {
                    SampleStorageHelper.LoseSample(sample, "its storage does not exist");
                }
            }
        }

        private static void MoveSamples(List<LabProcedure> samples, TileObject originalObject, TileObject newObject)
        {
            foreach (LabProcedure sample in samples)
            {
                sample.m_state.m_usedEquipment = newObject;
                SampleStorageHelper.m_movedSamples.Add(sample);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"sample {SampleStorageHelper.GetDescription(sample)}, state {sample.m_state.m_labProcedureState}, moved with {newObject.m_state.m_gameDBObject.Entry.DatabaseID} from {originalObject.m_state.m_position} to {newObject.m_state.m_position}");
            }
        }

        /// <summary>
        /// Sample in the moved fridge or equipment belongs to the laboratory where it stands now, it is lost anywhere else.
        /// </summary>
        private static void CheckLaboratory(LabProcedure sample)
        {
            TileObject storage = sample.m_state.m_usedEquipment.GetEntity();
            GameDBProcedure labTest = LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry);

            // a sample delivered to the laboratory can be still assigned to the cabinet, when all fridges were in use
            bool inLaboratory = (sample.m_state.m_labProcedureState == LabProcedureState.ProcessingResults)
                || ((sample.m_state.m_labProcedureState == LabProcedureState.DeliveredToStatLab) && (storage != null) && storage.HasTag(Tags.Vanilla.MedicalFridge));

            if ((storage == null) || (labTest == null) || (!inLaboratory))
            {
                return;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(storage);

            if ((room != null) && (room == sample.m_state.m_statLab.GetEntity()))
            {
                return;
            }

            // the laboratory does not have to be valid now, the sample waits until it is
            if ((room == null) || (!labTest.RequiredRoomTags.Any(t => room.m_roomPersistentData.m_roomType.Entry.HasTag(t))))
            {
                SampleStorageHelper.LoseSample(sample, "its storage was moved out of laboratory");
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"sample {SampleStorageHelper.GetDescription(sample)}, moved to laboratory {room.m_roomPersistentData.m_roomType.Entry.DatabaseID}");

            sample.m_state.m_statLab = room;
        }

        /// <summary>
        /// Lab specialists who walk to a moved cabinet go to its new place. Other objects are reserved for the whole way and can not be moved.
        /// </summary>
        private static void RedirectLabSpecialists()
        {
            foreach (BehaviorLabSpecialist labSpecialist in Hospital.Instance.m_characters
                .Select(c => c.GetComponent<BehaviorLabSpecialist>())
                .Where(ls => (ls != null) && (ls.m_state.m_labSpecialistState == LabSpecialistState.GoingForSampleFromHospitalizedPatient)))
            {
                LabProcedure sample = labSpecialist.m_state.m_currentLabProcedure.GetEntity();
                TileObject cabinet = sample?.m_state.m_usedEquipment.GetEntity();

                if ((cabinet != null) && SampleStorageHelper.m_movedSamples.Contains(sample))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, going to moved cabinet");

                    labSpecialist.GetComponent<WalkComponent>().SetDestination(cabinet.GetDefaultUsePosition(), cabinet.GetFloorIndex(), MovementType.WALKING);
                }
            }
        }

        /// <summary>
        /// Checks whether the sample waits in an object which is not on the map. Samples in work are checked by lab specialists.
        /// </summary>
        private static bool IsStorageMissing(LabProcedure sample)
        {
            switch (sample.m_state.m_labProcedureState)
            {
                case LabProcedureState.SamplingFinished:
                case LabProcedureState.DeliveredToStatLab:
                case LabProcedureState.ProcessingResults:
                    break;
                default:
                    return false;
            }

            if ((sample.m_state.m_usedEquipment.m_entityID == 0U)
                || (LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry) == null))
            {
                // sample without storage
                return false;
            }

            TileObject storage = sample.m_state.m_usedEquipment.GetEntity();

            return (storage == null)
                || ((!storage.m_state.m_attachedToCharacter)
                    && (!SampleStorageHelper.m_heldObjects.Contains(storage))
                    && (!SampleStorageHelper.IsOnMap(storage)));
        }

        /// <summary>
        /// Removes the sample. Taking of the sample is not finished examination anymore, a doctor can order it again.
        /// </summary>
        private static void LoseSample(LabProcedure sample, string reason)
        {
            Entity patient = sample.m_state.m_patient.GetEntity();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"sample {SampleStorageHelper.GetDescription(sample)}, state {sample.m_state.m_labProcedureState}, lost, {reason}");

            // finished lab procedures are removed in LabProcedureManager.UpdateLabProcedures
            sample.SwitchState(LabProcedureState.Finished);

            if (patient == null)
            {
                return;
            }

            SampleStorageHelper.RemoveFinishedSampling(patient, sample);

            patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_labProcedures.Remove(sample);
            LabResultsHelper.OnSampleLost(patient.GetComponent<BehaviorPatient>());
        }

        /// <summary>
        /// Removes taking of the sample from finished examinations of the patient, a doctor can order it again.
        /// </summary>
        public static void RemoveFinishedSampling(Entity patient, LabProcedure sample)
        {
            ProcedureQueue procedureQueue = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;
            int index = procedureQueue.m_finishedExaminations.FindLastIndex(es => es.m_examination.Entry == sample.m_state.m_examination.Entry);

            if (index >= 0)
            {
                procedureQueue.m_finishedExaminations.RemoveAt(index);
            }
        }

        private static IEnumerable<LabProcedure> GetSamples(TileObject tileObject)
        {
            return LabProcedureManager.Instance.m_labProcedures
                .Where(lp => (lp.m_state.m_usedEquipment.m_entityID == tileObject.GetEntityID()) && SampleStorageHelper.IsUnfinished(lp));
        }

        private static bool IsUnfinished(LabProcedure sample)
        {
            return (sample.m_state.m_labProcedureState != LabProcedureState.ResultsReady)
                && (sample.m_state.m_labProcedureState != LabProcedureState.Finished);
        }

        private static bool IsSameType(TileObject first, TileObject second)
        {
            return first.m_state.m_gameDBObject.Entry == second.m_state.m_gameDBObject.Entry;
        }

        private static bool IsOnMap(TileObject tileObject)
        {
            Vector2i position = tileObject.m_state.m_position;
            TileObjects tile = Hospital.Instance.m_floors[tileObject.GetFloorIndex()].m_tileObjects[position.m_x, position.m_y];

            // TileObjects.GetAllObjects uses one shared list, it can be just enumerated by the game
            return (tile.m_centerObject == tileObject)
                || (tile.m_attachmentObject == tileObject)
                || (tile.m_ObjectNW == tileObject)
                || (tile.m_ObjectNE == tileObject)
                || (tile.m_ObjectSW == tileObject)
                || (tile.m_ObjectSE == tileObject);
        }

        private static string GetDescription(LabProcedure sample)
        {
            return $"{sample.m_state.m_examination.Entry?.DatabaseID} of patient {sample.m_state.m_patient.GetEntity()?.Name ?? "NULL"}";
        }
    }
}
