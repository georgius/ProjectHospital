using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Realistic laboratory tests: steps of lab tests are changed in the database in memory when the game starts, database files are not changed.
    /// </summary>
    public static class RealisticLabTestsHelper
    {
        /// <summary>
        /// <c>true</c> when lab tests were changed in this run of the game (the option requires restart).
        /// </summary>
        public static bool IsApplied { get; private set; }

        /// <summary>
        /// Gets skill of the lab specialist used in the blocking step, <c>null</c> when the step has no own skill
        /// (lab tests are not changed, or unknown equipment e.g. from other mods).
        /// </summary>
        public static string GetStepSkill(RequiredEquipment step)
        {
            if ((!RealisticLabTestsHelper.IsApplied) || (!step.BlocksSpecialist))
            {
                return null;
            }

            switch (step.Tag)
            {
                case Tags.Vanilla.StatLabExam:
                case Tags.Vanilla.LabEquipment:
                    return Tweakable.Mod.LabTestStatLabExamSkill();
                case Tags.Vanilla.BiohazardTrash:
                    return Tweakable.Mod.LabTestBiohazardTrashSkill();
                case Tags.Vanilla.CleanHands:
                    return Tweakable.Mod.LabTestCleanHandsSkill();
                case Tags.Vanilla.FumeHood:
                    return Tweakable.Mod.LabTestFumeHoodSkill();
                case Tags.Vanilla.Microscope:
                    return Tweakable.Mod.LabTestMicroscopeSkill();
                default:
                    return null;
            }
        }

        /// <summary>
        /// Changes steps of all lab tests done in medical laboratories (including DLCs and other mods).
        /// </summary>
        public static void ChangeLabTests()
        {
            RealisticLabTestsHelper.IsApplied = true;

            float statLabExamHours = Tweakable.Mod.LabTestStatLabExamMinutes() / 60f;

            // other steps: tag, duration (minutes), blocks lab specialist
            Dictionary<string, KeyValuePair<int, bool>> steps = new Dictionary<string, KeyValuePair<int, bool>>
            {
                { Tags.Vanilla.BiohazardTrash, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestBiohazardTrashMinutes(), true) },
                { Tags.Vanilla.CleanHands, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestCleanHandsMinutes(), true) },
                { Tags.Vanilla.FumeHood, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestFumeHoodMinutes(), true) },
                { Tags.Vanilla.Microscope, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestMicroscopeMinutes(), true) },
                { Tags.Vanilla.Incubator, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestIncubatorMinutes(), false) },
                { Tags.Vanilla.HematologyAnalyzer, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestHematologyAnalyzerMinutes(), false) },
                { Tags.Vanilla.LabAnalyzer, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestLabAnalyzerMinutes(), false) },
                { Tags.Vanilla.StoolAnalyzer, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestStoolAnalyzerMinutes(), false) },
                { Tags.Vanilla.Ultracentrifuge, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestUltracentrifugeMinutes(), false) },
                { Tags.Vanilla.Ria, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestRiaMinutes(), false) },
                { Tags.Vanilla.RiaLowerCase, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestRiaMinutes(), false) },
                { Tags.Vanilla.ThermalCycler, new KeyValuePair<int, bool>(Tweakable.Mod.LabTestThermalCyclerMinutes(), false) },
            };

            PropertyInfo durationHoursProperty = typeof(RequiredEquipment).GetProperty(nameof(RequiredEquipment.DurationHours), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo durationHoursSetMethod = durationHoursProperty.GetSetMethod(true);

            PropertyInfo blocksSpecialistProperty = typeof(RequiredEquipment).GetProperty(nameof(RequiredEquipment.BlocksSpecialist), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo blocksSpecialistSetMethod = blocksSpecialistProperty.GetSetMethod(true);

            // more sampling examinations can use the same lab test
            HashSet<GameDBExamination> changedLabTests = new HashSet<GameDBExamination>();

            foreach (GameDBExamination examination in Database.Instance.GetEntries<GameDBExamination>())
            {
                if ((LaboratoryHelper.GetLabTest(examination) == null) || (!changedLabTests.Add(examination.LabTestingExaminationRef.Entry)))
                {
                    continue;
                }

                GameDBExamination labTest = examination.LabTestingExaminationRef.Entry;
                bool firstStatLabExam = true;

                foreach (RequiredEquipment step in labTest.Procedure.RequiredEquipment)
                {
                    if ((step.Tag == Tags.Vanilla.StatLabExam) || (step.Tag == Tags.Vanilla.LabEquipment))
                    {
                        durationHoursSetMethod.Invoke(step, new object[] { statLabExamHours });

                        if (firstStatLabExam)
                        {
                            // the sample is prepared by the lab specialist
                            blocksSpecialistSetMethod.Invoke(step, new object[] { true });
                            firstStatLabExam = false;
                        }
                    }
                    else if (steps.ContainsKey(step.Tag))
                    {
                        durationHoursSetMethod.Invoke(step, new object[] { steps[step.Tag].Key / 60f });
                        blocksSpecialistSetMethod.Invoke(step, new object[] { steps[step.Tag].Value });
                    }
                    else
                    {
                        Debug.Log(MethodBase.GetCurrentMethod(), $"Lab test {labTest.DatabaseID}, step {step.Tag} is not changed");
                    }
                }

                Debug.Log(MethodBase.GetCurrentMethod(), $"Lab test {labTest.DatabaseID}, steps: {RealisticLabTestsHelper.GetStepsDescription(labTest)}");
            }
        }

        private static string GetStepsDescription(GameDBExamination labTest)
        {
            List<string> steps = new List<string>();

            foreach (RequiredEquipment step in labTest.Procedure.RequiredEquipment)
            {
                steps.Add($"{step.Tag} {(step.DurationHours * 60f).ToString("0.#", CultureInfo.InvariantCulture)} min{(step.BlocksSpecialist ? " blocking" : string.Empty)}");
            }

            return string.Join(", ", steps.ToArray());
        }
    }
}
