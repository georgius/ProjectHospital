using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges .Lopital
{
    [HarmonyPatch(typeof(HiringManager))]
    public static class HiringManagerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HiringManager), nameof(HiringManager.GenerateAvailableCharacters))]
        public static bool GenerateAvailableCharactersPrefix(AvailableCharacters availableCharacters, GameDBDepartment gameDBDepartment, LopitalTypes characterType, bool forceAllcharacters, HiringManager __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_forceEmployeeLowestHireLevel[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            int numberOfCharactersForHire = SettingsManager.Instance.m_gameSettings.m_numberOfCharactersForHire;

            if (forceAllcharacters || characterType == LopitalTypes.CharacterDoctor)
            {
                for (int i = availableCharacters.m_availableNormalDoctors.Count; i < numberOfCharactersForHire; i++)
                {
                    Entity entity = LopitalEntityFactory.CreateCharacterDoctor(gameDBDepartment, null, Vector2i.ZERO_VECTOR, Levels.Doctors.Intern, Levels.Doctors.Intern, null, null);
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredForDepartment = gameDBDepartment;
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredLevel = entity.GetComponent<EmployeeComponent>().m_state.m_level;
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredSalaryRandomization = UnityEngine.Random.Range(0f, 1f);
                    availableCharacters.m_availableNormalDoctors.Add(entity);
                    PortraitManager.Instance.CreatePortraitSlot(entity);
                    entity.GetComponent<EmployeeComponent>().m_state.m_employeeType = LopitalTypes.CharacterDoctor;
                }
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterDoctorWithInterns)
            {
                for (int i = availableCharacters.m_availableDoctorsWithInterns.Count; i < numberOfCharactersForHire; i++)
                {
                    Entity entity = LopitalEntityFactory.CreateCharacterDoctor(gameDBDepartment, null, Vector2i.ZERO_VECTOR, Levels.Doctors.Intern, Levels.Doctors.Intern, null, null);
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredForDepartment = gameDBDepartment;
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredLevel = entity.GetComponent<EmployeeComponent>().m_state.m_level;
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredSalaryRandomization = UnityEngine.Random.Range(0f, 1f);
                    availableCharacters.m_availableDoctorsWithInterns.Add(entity);
                    PortraitManager.Instance.CreatePortraitSlot(entity);
                    entity.GetComponent<EmployeeComponent>().m_state.m_employeeType = LopitalTypes.CharacterDoctorWithInterns;
                }
            }

            if (gameDBDepartment.SecondDoctorSpecializations != null)
            {
                if (forceAllcharacters || characterType == LopitalTypes.CharacterSurgeon)
                {
                    availableCharacters.m_availableSurgeons?.Clear();
                }

                if (forceAllcharacters || characterType == LopitalTypes.CharacterAnesteziologist)
                {
                    availableCharacters.m_availableAnesteziologists?.Clear();
                }

                if (forceAllcharacters || characterType == LopitalTypes.CharacterAdvancedDiagnoses)
                {
                    availableCharacters.m_availableAdvancedDiagnoses?.Clear();
                }
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterNurse)
            {
                for (int i = availableCharacters.m_availableNormalNurses.Count; i < numberOfCharactersForHire; i++)
                {
                    Entity entity = LopitalEntityFactory.CreateCharacterNurse(null, Vector2i.ZERO_VECTOR, Levels.Nurses.NursingIntern, Levels.Nurses.NursingIntern, null, null);
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredForDepartment = gameDBDepartment;
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredLevel = entity.GetComponent<EmployeeComponent>().m_state.m_level;
                    entity.GetComponent<EmployeeComponent>().m_state.m_hiredSalaryRandomization = UnityEngine.Random.Range(0f, 1f);
                    availableCharacters.m_availableNormalNurses.Add(entity);
                    PortraitManager.Instance.CreatePortraitSlot(entity);
                    entity.GetComponent<EmployeeComponent>().m_state.m_employeeType = LopitalTypes.CharacterNurse;
                }
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterReceptionist)
            {
                availableCharacters.m_availableReceptionists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterSurgeryNurse)
            {
                availableCharacters.m_availableSurgeryNurses?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterSpecialistNurse)
            {
                availableCharacters.m_availableSpecialistNurses?.Clear();
            }

            if ((forceAllcharacters || characterType == LopitalTypes.CharacterTechnologist) && (!HiringManagerPatch.RequiresBiochemistry(gameDBDepartment)))
            {
                for (int i = availableCharacters.m_availableTechnologists.Count; i < numberOfCharactersForHire; i++)
                {
                    Entity entity10 = LopitalEntityFactory.CreateCharacterLabSpecialist(gameDBDepartment, null, Vector2i.ZERO_VECTOR, Levels.LabSpecialists.JuniorScientist, Levels.LabSpecialists.JuniorScientist, null, null);
                    entity10.GetComponent<EmployeeComponent>().m_state.m_hiredForDepartment = gameDBDepartment;
                    entity10.GetComponent<EmployeeComponent>().m_state.m_hiredLevel = entity10.GetComponent<EmployeeComponent>().m_state.m_level;
                    entity10.GetComponent<EmployeeComponent>().m_state.m_hiredSalaryRandomization = UnityEngine.Random.Range(0f, 1f);
                    availableCharacters.m_availableTechnologists.Add(entity10);
                    PortraitManager.Instance.CreatePortraitSlot(entity10);
                    entity10.GetComponent<EmployeeComponent>().m_state.m_employeeType = LopitalTypes.CharacterTechnologist;
                }
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterAdvancedBiochemist)
            {
                availableCharacters.m_availableAdvancedBiochemists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterRadiolog)
            {
                availableCharacters.m_availableRadiologists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterPharmacologist)
            {
                availableCharacters.m_availablePharmacologists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterVendorJanitor)
            {
                availableCharacters.m_availableVendorJanitors?.Clear();                
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterManagerJanitor)
            {
                availableCharacters.m_availableManagerJanitors?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterUSGTechnologist)
            {
                availableCharacters.m_availableUSGTechnologists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterNeurolog)
            {
                availableCharacters.m_availableNeurologists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterCardiolog)
            {
                availableCharacters.m_availableCardiologists?.Clear();
            }

            if (forceAllcharacters || characterType == LopitalTypes.CharacterJanitor)
            {
                for (int i = availableCharacters.m_availableNormalJanitors.Count; i < numberOfCharactersForHire; i++)
                {
                    Entity entity19 = LopitalEntityFactory.CreateCharacterJanitor(null, Vector2i.ZERO_VECTOR, Levels.Janitors.Janitor, Levels.Janitors.Janitor, null, null);
                    entity19.GetComponent<EmployeeComponent>().m_state.m_hiredForDepartment = gameDBDepartment;
                    entity19.GetComponent<EmployeeComponent>().m_state.m_hiredLevel = entity19.GetComponent<EmployeeComponent>().m_state.m_level;
                    entity19.GetComponent<EmployeeComponent>().m_state.m_hiredSalaryRandomization = UnityEngine.Random.Range(0f, 1f);
                    availableCharacters.m_availableNormalJanitors.Add(entity19);
                    PortraitManager.Instance.CreatePortraitSlot(entity19);
                    entity19.GetComponent<EmployeeComponent>().m_state.m_employeeType = LopitalTypes.CharacterJanitor;
                }
            }

            return false;
        }

        // With [AGC] Biochemistry lab employee, lab specialists in Medical laboratories must have Biochemistry specialization,
        // so candidates without it (plain lab specialists, vanilla level 1-4 or generated earlier / loaded from a save) are removed.
        // Biochemists are offered only by the Advanced biochemist button (none when lowest hire level is forced, like receptionists).
        [HarmonyPostfix]
        [HarmonyPatch(typeof(HiringManager), nameof(HiringManager.GenerateAvailableCharacters))]
        public static void GenerateAvailableCharactersPostfix(AvailableCharacters availableCharacters, GameDBDepartment gameDBDepartment, LopitalTypes characterType, bool forceAllcharacters, HiringManager __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            if ((forceAllcharacters || characterType == LopitalTypes.CharacterTechnologist)
                && HiringManagerPatch.RequiresBiochemistry(gameDBDepartment)
                && (availableCharacters.m_availableTechnologists != null)
                && (availableCharacters.m_availableTechnologists.Count > 0))
            {
                // destroys the entities and their portraits, then clears the list
                __instance.DestroyAvailableCharacters(availableCharacters, LopitalTypes.CharacterTechnologist, false);
            }

            if ((forceAllcharacters || characterType == LopitalTypes.CharacterNurse) && RadiologyNursesStationHelper.IsRadiology(gameDBDepartment))
            {
                // vanilla has no candidates for nurses in departments without diagnoses
                RadiologyNursesStationHelper.GenerateNurses(availableCharacters, gameDBDepartment);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HiringManager), nameof(HiringManager.Hire))]
        public static void HirePrefix(HiringManager __instance, out Entity __state)
        {
            // vanilla clears the hired character at the end of the method
            __state = __instance.HiredCharacter;
        }

        // Vanilla validates rooms in Floor.AddCharacter, before EmployeeComponent.FindWorkplace sets the home room.
        // Vanilla AddToHospital sets the home room earlier, the mod's AddToHospital patches don't (employee goes to common room or home),
        // so the room of the hired employee would stay MISSING_STAFF until the next validation (e.g. building another room).
        [HarmonyPostfix]
        [HarmonyPatch(typeof(HiringManager), nameof(HiringManager.Hire))]
        public static void HirePostfix(Entity __state)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            EmployeeComponent employeeComponent = __state?.GetComponent<EmployeeComponent>();
            Room homeRoom = (employeeComponent?.m_state.m_homeRoom != null) ? employeeComponent.m_state.m_homeRoom.GetEntity() : null;

            if (homeRoom != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__state.Name}, hired to {homeRoom.m_roomPersistentData.m_roomType.Entry.DatabaseID}, validating rooms");

                Hospital.Instance.m_floors[homeRoom.GetFloorIndex()].ValidateRooms();
            }

            // vanilla AddToHospital sets also the supervisor, the mod's AddToHospital patches don't
            // (without it only employees hired before the chief doctor was chosen would have a supervisor)
            if (employeeComponent != null)
            {
                employeeComponent.CheckChiefNodiagnoseDepartment(__state.GetComponent<BehaviorJanitor>() != null);
            }
        }

        private static bool RequiresBiochemistry(GameDBDepartment gameDBDepartment)
        {
            return ViewSettingsPatch.m_enabled
                && ViewSettingsPatch.m_labEmployeeBiochemistry[SettingsManager.Instance.m_viewSettings].m_value
                && (gameDBDepartment != null)
                && (gameDBDepartment == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories));
        }
    }
}
