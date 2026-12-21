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
        /// Changes steps of all lab tests done in medical laboratories (including DLCs and other mods).
        /// </summary>
        public static void ChangeLabTests()
        {
            float statLabExamHours = Tweakable.Mod.LabTestStatLabExamMinutes() / 60f;
            float biohazardTrashHours = Tweakable.Mod.LabTestBiohazardTrashMinutes() / 60f;
            float cleanHandsHours = Tweakable.Mod.LabTestCleanHandsMinutes() / 60f;
            float fumeHoodHours = Tweakable.Mod.LabTestFumeHoodMinutes() / 60f;
            float microscopeHours = Tweakable.Mod.LabTestMicroscopeMinutes() / 60f;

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
                    else if (step.Tag == Tags.Vanilla.BiohazardTrash)
                    {
                        durationHoursSetMethod.Invoke(step, new object[] { biohazardTrashHours });
                        blocksSpecialistSetMethod.Invoke(step, new object[] { true });
                    }
                    else if (step.Tag == Tags.Vanilla.CleanHands)
                    {
                        durationHoursSetMethod.Invoke(step, new object[] { cleanHandsHours });
                        blocksSpecialistSetMethod.Invoke(step, new object[] { true });
                    }
                    else if (step.Tag == Tags.Vanilla.FumeHood)
                    {
                        durationHoursSetMethod.Invoke(step, new object[] { fumeHoodHours });
                        blocksSpecialistSetMethod.Invoke(step, new object[] { true });
                    }
                    else if (step.Tag == Tags.Vanilla.Microscope)
                    {
                        durationHoursSetMethod.Invoke(step, new object[] { microscopeHours });
                        blocksSpecialistSetMethod.Invoke(step, new object[] { true });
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
