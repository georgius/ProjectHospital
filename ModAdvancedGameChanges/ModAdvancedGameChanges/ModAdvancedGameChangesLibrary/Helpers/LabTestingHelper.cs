using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Lab tests done by lab specialists of the laboratory on-call room. The lab specialist takes one sample from the fridge of its laboratory
    /// and does steps of the test. The steps are isolated: after each of them the lab specialist can fulfill needs or go home, and when the equipment works alone,
    /// the lab specialist is free for other work. The sample stays in the equipment and the test is continued by any free lab specialist.
    /// </summary>
    /// <remarks>
    /// Vanilla returns to the work desk before each step and looks for the equipment in that room, but the desk is in the on-call room.
    /// States of the sample: DeliveredToStatLab = in the fridge, ReservedForTesting = somebody goes for it or carries it to the equipment,
    /// BeingTested = in the equipment, ProcessingResults = the step is finished, waits in the equipment for the next step.
    /// The place of the sample is always <see cref="LabProcedurePersistentData.m_usedEquipment"/>.
    /// </remarks>
    public static class LabTestingHelper
    {
        /// <summary>
        /// Sends lab specialists for samples which can be tested now, started tests first, then samples in fridges,
        /// both by priority of the patient and then by time of sampling.
        /// Each sample gets the best free lab specialist, it does not have to be this one.
        /// </summary>
        /// <returns><c>true</c> when this lab specialist goes for a sample.</returns>
        public static bool TryGoForTest(BehaviorLabSpecialist labSpecialist)
        {
            return LabTestingHelper.TryGoForTest(labSpecialist, LabProcedureState.ProcessingResults)
                || LabTestingHelper.TryGoForTest(labSpecialist, LabProcedureState.DeliveredToStatLab);
        }

        private static bool TryGoForTest(BehaviorLabSpecialist labSpecialist, LabProcedureState state)
        {
            List<LabProcedure> samples = LabTestingHelper.GetOrderedSamples(state);

            foreach (LabProcedure sample in samples)
            {
                Room laboratory;
                TileObject storage;

                if (!LabTestingHelper.CanTest(labSpecialist, sample, out laboratory, out storage))
                {
                    continue;
                }

                if (LabTestingHelper.IsLastStepFinished(sample))
                {
                    // any free lab specialist can write the report
                    sample.m_state.m_statLab = laboratory;
                    LabTestingHelper.StartReport(labSpecialist, sample);
                    return true;
                }

                BehaviorLabSpecialist tester = LaboratoryHelper.SelectTester(labSpecialist, sample);
                LabTestingHelper.GoForSample(tester, sample, laboratory, storage);

                if (tester == labSpecialist)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks whether the lab specialist can take the sample from its storage and start the next step now.
        /// </summary>
        private static bool CanTest(BehaviorLabSpecialist labSpecialist, LabProcedure sample, out Room laboratory, out TileObject storage)
        {
            laboratory = null;
            storage = null;

            if ((!LaboratoryHelper.IsQualified(labSpecialist, sample)) || (!LabTestingHelper.HasNextStepSkill(labSpecialist, sample)))
            {
                return false;
            }

            laboratory = LabTestingHelper.GetLaboratory(labSpecialist, sample);

            if (LabTestingHelper.IsLastStepFinished(sample))
            {
                // only the report is missing, it can be always written: at own desk when there is no free one in the laboratory
                return (laboratory != null) && (!LabTestingHelper.IsLastStepBeingLeft(labSpecialist, sample));
            }

            storage = LabTestingHelper.GetFreeStorage(labSpecialist, sample, laboratory);

            return (storage != null) && LabTestingHelper.IsEquipmentAvailable(labSpecialist, sample, laboratory);
        }

        /// <summary>
        /// Checks whether other lab specialist is still at the equipment of the last step. The sample is switched to the next step when the time of the step is over,
        /// but the lab specialist finishes work at the equipment a while later and then writes the report (or unassigns the test, see <see cref="UpdateStoppedUsingEquipment"/>).
        /// </summary>
        private static bool IsLastStepBeingLeft(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            return labSpecialist.GetDepartment().m_departmentPersistentData.m_labSpecialists
                .Select(ls => ls.GetEntity()?.GetComponent<BehaviorLabSpecialist>())
                .Any(ls => (ls != null)
                    && (ls != labSpecialist)
                    && ((ls.m_state.m_labSpecialistState == LabSpecialistState.UsingEquipment) || (ls.m_state.m_labSpecialistState == LabSpecialistState.StoppedUsingEquipment))
                    && (ls.m_state.m_currentLabProcedure.GetEntity() == sample));
        }

        /// <summary>
        /// Checks whether the lab specialist has the skill of the next step. Without it he or she can not use the equipment,
        /// the sample waits for other lab specialist. Steps without own skill (e.g. the equipment works alone) can be done by anybody qualified for the test.
        /// </summary>
        public static bool HasNextStepSkill(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            if (LabTestingHelper.IsLastStepFinished(sample))
            {
                return true;
            }

            string skill = RealisticLabTestsHelper.GetStepSkill(LabTestingHelper.GetNextStep(sample));

            return (skill == null) || labSpecialist.GetComponent<EmployeeComponent>().HasSkill(skill);
        }

        private static List<LabProcedure> GetOrderedSamples(LabProcedureState state)
        {
            return LaboratoryHelper.OrderByPriority(LabProcedureManager.Instance.m_labProcedures
                .Where(lp => (lp.m_state.m_labProcedureState == state) && LabTestingHelper.IsSampleValid(lp)))
                .ToList();
        }

        /// <summary>
        /// Checks whether other started test, which is before the current one (by priority of the patient, then by time of sampling), can be continued now.
        /// </summary>
        private static bool IsMoreUrgentTestWaiting(BehaviorLabSpecialist labSpecialist, LabProcedure currentSample)
        {
            Room laboratory;
            TileObject storage;

            return LabTestingHelper.GetOrderedSamples(LabProcedureState.ProcessingResults)
                .TakeWhile(lp => lp != currentSample)
                .Any(lp => LabTestingHelper.CanTest(labSpecialist, lp, out laboratory, out storage));
        }

        private static void GoForSample(BehaviorLabSpecialist labSpecialist, LabProcedure sample, Room laboratory, TileObject storage)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, going to test sample {LabTestingHelper.GetDescription(sample)}, taking from {storage.m_state.m_gameDBObject.Entry.DatabaseID}");

            sample.m_state.m_statLab = laboratory;
            sample.m_state.m_usedEquipment = storage;
            sample.SwitchState(LabProcedureState.ReservedForTesting);

            labSpecialist.m_state.m_currentLabProcedure = sample;
            labSpecialist.SwitchState(LabSpecialistState.GoingForSample);

            LaboratoryHelper.ShowTestBubble(labSpecialist, sample);
            labSpecialist.GetComponent<UseComponent>().ReserveObject(storage);
            labSpecialist.GetComponent<WalkComponent>().SetDestination(storage.GetDefaultUsePosition(), storage.GetFloorIndex(), MovementType.WALKING);
        }

        /// <summary>
        /// The lab specialist arrived to the fridge or to the equipment with the sample.
        /// </summary>
        public static void UpdateGoingForSample(BehaviorLabSpecialist labSpecialist)
        {
            if (labSpecialist.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            LabProcedure sample = labSpecialist.m_state.m_currentLabProcedure.GetEntity();

            if ((!LabTestingHelper.IsSampleValid(sample)) || (sample.m_state.m_usedEquipment.GetEntity() == null))
            {
                LabTestingHelper.StopTesting(labSpecialist, "sample or its storage does not exist");
                return;
            }

            labSpecialist.GetComponent<UseComponent>().Activate(UseComponentMode.SINGLE_USE);
            labSpecialist.SwitchState(LabSpecialistState.TakingSample);
        }

        /// <summary>
        /// The sample is taken, the lab specialist carries it to the equipment of the next step.
        /// </summary>
        public static void UpdateTakingSample(BehaviorLabSpecialist labSpecialist)
        {
            if (labSpecialist.GetComponent<UseComponent>().IsBusy())
            {
                return;
            }

            labSpecialist.GetComponent<SpeechComponent>().HideBubble();
            LabTestingHelper.StartNextStep(labSpecialist);
        }

        /// <summary>
        /// Checks the sample when the lab specialist walks to the equipment with it.
        /// </summary>
        /// <returns><c>true</c> when the original method can start the step.</returns>
        public static bool CheckGoingToEquipment(BehaviorLabSpecialist labSpecialist)
        {
            if (labSpecialist.GetComponent<WalkComponent>().IsBusy())
            {
                return true;
            }

            LabProcedure sample = labSpecialist.m_state.m_currentLabProcedure.GetEntity();

            if (LabTestingHelper.IsSampleValid(sample) && (sample.m_state.m_usedEquipment.GetEntity() != null))
            {
                return true;
            }

            labSpecialist.GetComponent<SpeechComponent>().HideBubble();
            LabTestingHelper.StopTesting(labSpecialist, "sample or equipment does not exist");

            return false;
        }

        /// <summary>
        /// The lab specialist finished work at the equipment. The test is unassigned from the lab specialist when the equipment works alone,
        /// when he or she has to leave (needs, end of shift, dismissal, training) or when there is a more urgent test. Otherwise he or she continues with the next step.
        /// </summary>
        public static void UpdateStoppedUsingEquipment(BehaviorLabSpecialist labSpecialist)
        {
            if (labSpecialist.GetComponent<UseComponent>().IsBusy())
            {
                return;
            }

            LabProcedure sample = labSpecialist.m_state.m_currentLabProcedure.GetEntity();

            if (!LabTestingHelper.IsSampleValid(sample))
            {
                LabTestingHelper.StopTesting(labSpecialist, "sample does not exist");
                return;
            }

            if (sample.m_state.m_labProcedureState == LabProcedureState.BeingTested)
            {
                if (labSpecialist.m_state.m_currentEquipmentBlocking)
                {
                    // step without duration, it is finished in the next update of the sample
                    return;
                }

                if (sample.m_state.m_usedEquipment.GetEntity() != null)
                {
                    sample.ReserveEquipment();
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, equipment works alone, sample {LabTestingHelper.GetDescription(sample)}");

                labSpecialist.m_state.m_currentLabProcedure = null;
                labSpecialist.SwitchState(LabSpecialistState.Idle);
                return;
            }

            LabTestingHelper.AddStepSkillPoints(labSpecialist, sample);

            if (LabTestingHelper.IsLastStepFinished(sample))
            {
                // the sample is disposed, only the report is missing
                sample.m_state.m_usedEquipment = null;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, step finished, sample {LabTestingHelper.GetDescription(sample)}, next step {(LabTestingHelper.IsLastStepFinished(sample) ? "report" : sample.m_state.m_equipmentIndex.ToString(CultureInfo.InvariantCulture))}");

            // the step is finished, the sample waits in the equipment for anybody
            labSpecialist.m_state.m_currentLabProcedure = null;
            labSpecialist.SwitchState(LabSpecialistState.Idle);

            if (BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsTraining(labSpecialist))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, leaving, test unassigned, sample {LabTestingHelper.GetDescription(sample)}");
                return;
            }

            if (LabTestingHelper.IsMoreUrgentTestWaiting(labSpecialist, sample))
            {
                // selected in idle state
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, more urgent test is waiting, test unassigned, sample {LabTestingHelper.GetDescription(sample)}");
                return;
            }

            labSpecialist.m_state.m_currentLabProcedure = sample;
            LabTestingHelper.StartNextStep(labSpecialist);
        }

        /// <summary>
        /// Goes to the equipment of the next step with the sample, finishes the test when there is no other step.
        /// The sample waits when there is no free equipment, or when the lab specialist does not have the skill of the step.
        /// </summary>
        private static void StartNextStep(BehaviorLabSpecialist labSpecialist)
        {
            LabProcedure sample = labSpecialist.m_state.m_currentLabProcedure.GetEntity();

            if (!LabTestingHelper.IsSampleValid(sample))
            {
                LabTestingHelper.StopTesting(labSpecialist, "sample does not exist");
                return;
            }

            if (LabTestingHelper.IsLastStepFinished(sample))
            {
                LabTestingHelper.StartReport(labSpecialist, sample);
                return;
            }

            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();
            string tag = LabTestingHelper.GetNextStep(sample).Tag;

            if (!LabTestingHelper.HasNextStepSkill(labSpecialist, sample))
            {
                LabTestingHelper.StopTesting(labSpecialist, $"no skill {RealisticLabTestsHelper.GetStepSkill(LabTestingHelper.GetNextStep(sample))} for {tag}");
                return;
            }

            TileObject equipment = LabTestingHelper.FindEquipment(labSpecialist, sample, sample.m_state.m_statLab.GetEntity(), tag);

            if (equipment == null)
            {
                LabTestingHelper.StopTesting(labSpecialist, $"no free equipment {tag}");
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, sample {LabTestingHelper.GetDescription(sample)}, step {sample.m_state.m_equipmentIndex}, going to {tag}");

            // also shows bubble and sets whether the equipment blocks the lab specialist
            labSpecialist.SetProcedureTime(LabTestingHelper.GetStepSkillLevel(labSpecialist, LabTestingHelper.GetNextStep(sample)), sample);
            sample.m_state.m_usedEquipment = equipment;
            sample.SwitchState(LabProcedureState.ReservedForTesting);

            labSpecialist.GetComponent<UseComponent>().ReserveObject(equipment);
            walkComponent.SetDestination(equipment.GetDefaultUsePosition(), equipment.GetFloorIndex(), MovementType.WALKING);
            labSpecialist.SwitchState(LabSpecialistState.GoingToEquipment);
        }

        /// <summary>
        /// Gets skill level which divides time of the blocking step. A lab specialist without the skill of the step can not do it, see <see cref="HasNextStepSkill"/>.
        /// Steps without own skill use both biochemistry skills together (same as vanilla).
        /// </summary>
        private static float GetStepSkillLevel(BehaviorLabSpecialist labSpecialist, RequiredEquipment step)
        {
            string skill = RealisticLabTestsHelper.GetStepSkill(step);

            float skillLevel = (skill != null)
                ? LaboratoryHelper.GetSkillLevel(labSpecialist, skill)
                : LaboratoryHelper.GetSkillLevel(labSpecialist, Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION)
                    + LaboratoryHelper.GetSkillLevel(labSpecialist, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY);

            skillLevel = Mathf.Max(Skills.SkillLevelMinimum, skillLevel);

            if (step.BlocksSpecialist)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, step {step.Tag}, skill {skill ?? "both biochemistry skills"}, level {skillLevel.ToString("0.00", CultureInfo.InvariantCulture)}, minutes {(step.DurationHours * 60f / skillLevel).ToString("0.0", CultureInfo.InvariantCulture)}");
            }

            return skillLevel;
        }

        /// <summary>
        /// Adds points to the skill of the blocking step which the lab specialist just finished.
        /// </summary>
        private static void AddStepSkillPoints(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            RequiredEquipment[] steps = LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry).RequiredEquipment;
            int finishedStep = sample.m_state.m_equipmentIndex - 1;

            if ((finishedStep < 0) || (finishedStep >= steps.Length))
            {
                return;
            }

            string skill = RealisticLabTestsHelper.GetStepSkill(steps[finishedStep]);
            int skillPoints = Tweakable.Mod.LabTestStepSkillPoints();

            if ((skill != null) && (skillPoints > 0))
            {
                // nothing is added when the lab specialist does not have the skill
                labSpecialist.GetComponent<EmployeeComponent>().AddSkillPoints(skill, skillPoints, true);
            }
        }

        /// <summary>
        /// All steps on equipment are finished, the lab specialist writes the report. The test is finished after it, see <see cref="FinishTest"/>.
        /// </summary>
        private static void StartReport(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, going to write report, sample {LabTestingHelper.GetDescription(sample)}");

            if (!LabTestReportHelper.TryStartReport(labSpecialist, sample))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, report not started");

                labSpecialist.m_state.m_currentLabProcedure = null;
                labSpecialist.SwitchState(LabSpecialistState.Idle);
                LabTestingHelper.FinishTest(labSpecialist, sample);
            }
        }

        /// <summary>
        /// Results are ready, called when the report is finished.
        /// </summary>
        public static void FinishTest(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            Entity patient = sample.m_state.m_patient.GetEntity();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, results ready, sample {LabTestingHelper.GetDescription(sample)}");

            sample.SwitchState(LabProcedureState.ResultsReady);

            if (!RealisticLabTestsHelper.IsApplied)
            {
                // with realistic laboratory tests the points are added after each step,
                // nothing is added when the lab specialist does not have the skill
                int skillPoints = Tweakable.Vanilla.ExaminationLabSkillPoints();
                EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();
                employeeComponent.AddSkillPoints(Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION, skillPoints, true);
                employeeComponent.AddSkillPoints(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY, skillPoints, true);
            }

            if (patient.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                patient.GetComponent<ProcedureComponent>().FinishLabProceduresWithResultsReady();

                MedicalCondition medicalCondition = patient.GetComponent<BehaviorPatient>().m_state.m_medicalCondition;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, got result of {sample.m_state.m_examination.Entry.DatabaseID}, discovered symptoms {sample.m_state.m_uncoveredSymptomCount}, known symptoms '{string.Join(", ", medicalCondition.m_symptoms.Where(s => s.m_spawned && (!s.m_hidden)).Select(s => s.m_symptom.Entry.DatabaseID.ToString()).ToArray())}', possible diagnoses {medicalCondition.m_possibleDiagnoses.Count}");
            }
        }

        /// <summary>
        /// Stops work with the sample. Existing sample waits for any free lab specialist, in the fridge or in the equipment of the last step.
        /// </summary>
        private static void StopTesting(BehaviorLabSpecialist labSpecialist, string reason)
        {
            LabProcedure sample = labSpecialist.m_state.m_currentLabProcedure.GetEntity();
            UseComponent useComponent = labSpecialist.GetComponent<UseComponent>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, stopped testing, {reason}");

            if (LabTestingHelper.IsSampleValid(sample))
            {
                sample.SwitchState((sample.m_state.m_equipmentIndex == 0) ? LabProcedureState.DeliveredToStatLab : LabProcedureState.ProcessingResults);
            }

            if (useComponent.m_state.m_reservedObject != null)
            {
                useComponent.Interrupt();
            }

            labSpecialist.m_state.m_currentLabProcedure = null;
            labSpecialist.SwitchState(LabSpecialistState.Idle);
        }

        public static bool IsSampleValid(LabProcedure sample)
        {
            return (sample != null)
                && (!sample.m_state.m_abandoned)
                && (sample.m_state.m_labProcedureState != LabProcedureState.Finished)
                && (sample.m_state.m_labProcedureState != LabProcedureState.ResultsReady)
                && (sample.m_state.m_patient.GetEntity() != null)
                && (LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry) != null);
        }

        /// <summary>
        /// Gets laboratory with the sample, <c>null</c> when it can not be used now or belongs to other department.
        /// Other laboratory is selected when the laboratory was demolished.
        /// </summary>
        private static Room GetLaboratory(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            GameDBProcedure labTest = LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry);
            Room laboratory = sample.m_state.m_statLab.GetEntity();

            if (laboratory == null)
            {
                return LaboratoryHelper.SelectLaboratory(labTest, labSpecialist.GetDepartment(), null);
            }

            return (LaboratoryHelper.IsLaboratoryForTest(laboratory, labTest)
                    && (laboratory.m_roomPersistentData.m_department.GetEntity() == labSpecialist.GetDepartment()))
                ? laboratory
                : null;
        }

        /// <summary>
        /// Gets the fridge or the equipment with the sample, <c>null</c> when somebody else uses it.
        /// Any free fridge of the laboratory is used when the original one was removed.
        /// </summary>
        private static TileObject GetFreeStorage(BehaviorLabSpecialist labSpecialist, LabProcedure sample, Room laboratory)
        {
            if (laboratory == null)
            {
                return null;
            }

            TileObject storage = sample.m_state.m_usedEquipment.GetEntity();

            if ((storage == null) || (MapScriptInterface.Instance.GetRoomAt(storage) != laboratory))
            {
                return LabTestingHelper.FindFridge(labSpecialist, laboratory);
            }

            return ((storage.User == null) && (storage.Owner == null)) ? storage : null;
        }

        public static TileObject FindFridge(BehaviorLabSpecialist labSpecialist, Room laboratory)
        {
            return MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                labSpecialist.m_entity, null, labSpecialist.GetComponent<WalkComponent>().GetCurrentTile(), laboratory, Tags.Vanilla.MedicalFridge, AccessRights.STAFF, false, null, false);
        }

        private static TileObject FindEquipment(BehaviorLabSpecialist labSpecialist, LabProcedure sample, Room laboratory, string tag)
        {
            return MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                labSpecialist.m_entity, sample, labSpecialist.GetComponent<WalkComponent>().GetCurrentTile(), laboratory, tag, AccessRights.STAFF, false, null, false);
        }

        /// <summary>
        /// Checks whether there is free equipment for the next step, except equipment for samples which other lab specialists are just taking.
        /// </summary>
        private static bool IsEquipmentAvailable(BehaviorLabSpecialist labSpecialist, LabProcedure sample, Room laboratory)
        {
            if (LabTestingHelper.IsLastStepFinished(sample))
            {
                return true;
            }

            string tag = LabTestingHelper.GetNextStep(sample).Tag;

            if (LabTestingHelper.FindEquipment(labSpecialist, sample, laboratory, tag) == null)
            {
                return false;
            }

            int samplesOnTheWay = laboratory.m_roomPersistentData.m_department.GetEntity().m_departmentPersistentData.m_labSpecialists
                .Select(ls => ls.GetEntity()?.GetComponent<BehaviorLabSpecialist>())
                .Where(ls => (ls != null)
                    && ((ls.m_state.m_labSpecialistState == LabSpecialistState.GoingForSample) || (ls.m_state.m_labSpecialistState == LabSpecialistState.TakingSample)))
                .Select(ls => ls.m_state.m_currentLabProcedure.GetEntity())
                .Count(lp => LabTestingHelper.IsSampleValid(lp)
                    && (lp.m_state.m_statLab.GetEntity() == laboratory)
                    && (!LabTestingHelper.IsLastStepFinished(lp))
                    && (LabTestingHelper.GetNextStep(lp).Tag == tag));

            return LabTestingHelper.GetFreeEquipmentCount(laboratory, tag) > samplesOnTheWay;
        }

        private static int GetFreeEquipmentCount(Room laboratory, string tag)
        {
            Vector2i bottom = laboratory.m_roomPersistentData.m_positionBottom;
            Vector2i top = laboratory.m_roomPersistentData.m_positionTop;
            TileObjects[,] tileObjects = Hospital.Instance.m_floors[laboratory.GetFloorIndex()].m_tileObjects;

            // one object can be on more tiles
            HashSet<TileObject> equipment = new HashSet<TileObject>();

            for (int i = bottom.m_x; i <= top.m_x; i++)
            {
                for (int j = bottom.m_y; j <= top.m_y; j++)
                {
                    if (!laboratory.IsPositionInRoom(new Vector2i(i, j)))
                    {
                        continue;
                    }

                    foreach (TileObject tileObject in tileObjects[i, j].GetAllObjects())
                    {
                        if ((tileObject != null) && tileObject.HasTag(tag)
                            && (tileObject.User == null) && (tileObject.Owner == null)
                            && (!tileObject.IsBroken()) && tileObject.IsValid())
                        {
                            equipment.Add(tileObject);
                        }
                    }
                }
            }

            return equipment.Count;
        }

        /// <summary>
        /// Checks whether all steps on equipment are finished, only the report is missing.
        /// </summary>
        public static bool IsLastStepFinished(LabProcedure sample)
        {
            return sample.m_state.m_equipmentIndex >= LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry).RequiredEquipment.Length;
        }

        private static RequiredEquipment GetNextStep(LabProcedure sample)
        {
            return LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry).RequiredEquipment[sample.m_state.m_equipmentIndex];
        }

        private static string GetDescription(LabProcedure sample)
        {
            return $"{sample.m_state.m_examination.Entry.DatabaseID} of patient {sample.m_state.m_patient.GetEntity()?.Name ?? "NULL"} (priority {LaboratoryHelper.GetPriorityText(sample)})";
        }
    }
}
