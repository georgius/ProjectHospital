using Lopital;
using ModAdvancedGameChanges.Constants;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// All lab tests are done in medical laboratories. Laboratories of other departments (from DLCs and other mods)
    /// are removed, when all their examinations can be done in medical laboratories.
    /// </summary>
    public static class DepartmentLaboratoriesHelper
    {
        private static readonly string[] m_skippedDepartments = new string[]
        {
            Departments.Vanilla.MedicalLaboratories,
            Departments.Vanilla.Radiology,
            Departments.Mod.TrainingDepartment
        };

        private static readonly string[] m_roomListProperties = new string[]
        {
            nameof(GameDBDepartment.RequiredRoomsClinic),
            nameof(GameDBDepartment.SharedRoomsClinic),
            nameof(GameDBDepartment.RequiredRoomsHospitalization),
            nameof(GameDBDepartment.SharedRoomsHospitalization)
        };

        /// <summary>
        /// Laboratories which cannot be built in any department anymore.
        /// </summary>
        private static readonly HashSet<GameDBRoomType> m_removedLaboratories = new HashSet<GameDBRoomType>();

        /// <summary>
        /// Checks laboratories of all departments and removes them. Nothing is removed when any of them cannot be replaced by medical laboratories.
        /// </summary>
        /// <returns><see langword="false"/> when any laboratory cannot be replaced by medical laboratories.</returns>
        public static bool CheckAndRemoveLaboratories()
        {
            GameDBDepartment medicalLaboratories = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories);
            GameDBExamination[] examinations = Database.Instance.GetEntries<GameDBExamination>();

            HashSet<GameDBExamination> labTests = new HashSet<GameDBExamination>(examinations
                .Where(e => (e.LabTestingExaminationRef != null) && (e.LabTestingExaminationRef.Entry != null))
                .Select(e => e.LabTestingExaminationRef.Entry));

            Dictionary<GameDBDepartment, List<GameDBRoomType>> laboratories = new Dictionary<GameDBDepartment, List<GameDBRoomType>>();
            bool valid = true;

            foreach (GameDBDepartment department in Database.Instance.GetEntries<GameDBDepartment>())
            {
                if (m_skippedDepartments.Contains(department.DatabaseID.ToString()))
                {
                    continue;
                }

                foreach (GameDBRoomType room in GetRoomTypes(department).Where(r => r.HasTag(Tags.Vanilla.LabSpecialistWorkspace)).Distinct())
                {
                    List<GameDBExamination> roomExaminations = examinations.Where(e => IsDoneInRoom(e, room)).ToList();

                    if ((!room.HasTag(Tags.Vanilla.StatLab)) && (!roomExaminations.Any(e => labTests.Contains(e))))
                    {
                        // other workplace of lab specialists (sonography, cardiology, pharmacy, ...)
                        Debug.Log(MethodBase.GetCurrentMethod(), $"Department {department.DatabaseID}, room type {room.DatabaseID} is not a medical laboratory, not changed");
                        continue;
                    }

                    foreach (GameDBExamination examination in roomExaminations.Where(e => !CanBeDoneInMedicalLaboratories(e, medicalLaboratories)))
                    {
                        Debug.LogError(MethodBase.GetCurrentMethod(), $"Department {department.DatabaseID}, room type {room.DatabaseID}, examination {examination.DatabaseID} cannot be done in medical laboratories ({Departments.Vanilla.MedicalLaboratories})", null);
                        valid = false;
                    }

                    if (!laboratories.ContainsKey(department))
                    {
                        laboratories.Add(department, new List<GameDBRoomType>());
                    }
                    laboratories[department].Add(room);
                }
            }

            if (!valid)
            {
                return false;
            }

            foreach (KeyValuePair<GameDBDepartment, List<GameDBRoomType>> laboratory in laboratories)
            {
                RemoveRoomTypes(laboratory.Key, laboratory.Value);

                foreach (GameDBRoomType roomType in laboratory.Value)
                {
                    Debug.Log(MethodBase.GetCurrentMethod(), $"Department {laboratory.Key.DatabaseID}, removed room type {roomType.DatabaseID}, its examinations are done in medical laboratories");
                }
            }

            HashSet<GameDBRoomType> usedRoomTypes = new HashSet<GameDBRoomType>(Database.Instance.GetEntries<GameDBDepartment>().SelectMany(d => GetRoomTypes(d)));

            m_removedLaboratories.UnionWith(laboratories.Values.SelectMany(r => r).Where(r => !usedRoomTypes.Contains(r)));

            return true;
        }

        /// <summary>
        /// Lab specialists of medical laboratories are based in the laboratory on-call room. The room is added to the department
        /// and laboratories are not workplaces anymore, their equipment stays the same.
        /// </summary>
        public static void MoveLabSpecialistsToOnCallRoom()
        {
            GameDBDepartment medicalLaboratories = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories);
            GameDBRoomType onCallRoom = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Mod.LaboratoryOnCallRoom);

            if ((medicalLaboratories == null) || (onCallRoom == null))
            {
                Debug.LogError(MethodBase.GetCurrentMethod(), $"Department {Departments.Vanilla.MedicalLaboratories} or room type {RoomTypes.Mod.LaboratoryOnCallRoom} not found, medical laboratories not changed", null);
                return;
            }

            if (!GetRoomTypes(medicalLaboratories).Contains(onCallRoom))
            {
                List<GameDBDepartmentRoomRequirement> rooms = medicalLaboratories.RequiredRoomsClinic.ToList();

                // after the last mandatory room
                rooms.Insert(rooms.FindLastIndex(r => r.MinCount > 0) + 1, new GameDBDepartmentRoomRequirement()
                {
                    RoomDatabaseEntryRef = new DatabaseEntryRef<GameDBRoomType>(onCallRoom),
                    MinCount = 1,
                    MaxCount = 1
                });

                GetRoomListProperty(nameof(GameDBDepartment.RequiredRoomsClinic)).GetSetMethod(true).Invoke(medicalLaboratories, new object[] { rooms.ToArray() });

                Debug.Log(MethodBase.GetCurrentMethod(), $"Department {medicalLaboratories.DatabaseID}, added room type {onCallRoom.DatabaseID}");
            }

            PropertyInfo tagsProperty = typeof(GameDBRoomType).GetProperty(nameof(GameDBRoomType.Tags), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (GameDBRoomType laboratory in GetRoomTypes(medicalLaboratories).Where(r => r.HasTag(Tags.Vanilla.StatLab) && r.HasTag(Tags.Vanilla.LabSpecialistWorkspace)).Distinct().ToList())
            {
                tagsProperty.GetSetMethod(true).Invoke(laboratory, new object[] { laboratory.Tags.Where(t => t != Tags.Vanilla.LabSpecialistWorkspace).ToArray() });

                Debug.Log(MethodBase.GetCurrentMethod(), $"Room type {laboratory.DatabaseID}, removed tag {Tags.Vanilla.LabSpecialistWorkspace}");
            }
        }

        /// <summary>
        /// Medical laboratories have no waiting room: patients do not come there, lab specialists collect the samples.
        /// Waiting rooms in saved games stay there without any effect, the game checks allowed rooms only when a room is placed.
        /// </summary>
        public static void RemoveWaitingRoom()
        {
            GameDBDepartment medicalLaboratories = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories);
            GameDBRoomType waitingRoom = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom);

            if ((medicalLaboratories == null) || (waitingRoom == null))
            {
                Debug.LogError(MethodBase.GetCurrentMethod(), $"Department {Departments.Vanilla.MedicalLaboratories} or room type {RoomTypes.Vanilla.WaitingRoom} not found, medical laboratories not changed", null);
                return;
            }

            RemoveRoomTypes(medicalLaboratories, new List<GameDBRoomType>() { waitingRoom });

            Debug.Log(MethodBase.GetCurrentMethod(), $"Department {medicalLaboratories.DatabaseID}, removed room type {waitingRoom.DatabaseID}, patients do not come there");
        }

        /// <summary>
        /// Hides templates with removed laboratories, they cannot be placed in any department.
        /// Templates are offered by their tags. They are loaded later than the database.
        /// </summary>
        public static void HideRoomTemplates(Dictionary<string, Prefab> templates)
        {
            if ((m_removedLaboratories.Count == 0) || (templates == null))
            {
                return;
            }

            PropertyInfo tagsProperty = typeof(GameDBPrefabObject).GetProperty(nameof(GameDBPrefabObject.Tags), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (GameDBPrefabObject template in Database.Instance.GetEntries<GameDBPrefabObject>())
            {
                Prefab prefab;

                if ((template.Tags != null) && (template.Tags.Length > 0)
                    && (template.PrefabNW != null) && templates.TryGetValue(template.PrefabNW, out prefab) && (prefab != null)
                    && prefab.m_persistentData.m_rooms.Any(r => (r.m_roomType != null) && m_removedLaboratories.Contains(r.m_roomType.Entry)))
                {
                    tagsProperty.GetSetMethod(true).Invoke(template, new object[] { new string[0] });

                    Debug.Log(MethodBase.GetCurrentMethod(), $"Room template {template.DatabaseID}, hidden");
                }
            }
        }

        private static bool IsDoneInRoom(GameDBExamination examination, GameDBRoomType room)
        {
            return (examination.Procedure != null)
                && (examination.Procedure.RequiredRoomTags != null)
                && examination.Procedure.RequiredRoomTags.Any(tag => room.HasTag(tag));
        }

        private static bool CanBeDoneInMedicalLaboratories(GameDBExamination examination, GameDBDepartment medicalLaboratories)
        {
            return (medicalLaboratories != null)
                && (examination.Procedure.FallbackLabDepartmentRef != null)
                && (examination.Procedure.FallbackLabDepartmentRef.Entry == medicalLaboratories)
                && medicalLaboratories.CanHaveAnyRoom(examination.Procedure.RequiredRoomTags);
        }

        private static IEnumerable<GameDBRoomType> GetRoomTypes(GameDBDepartment department)
        {
            return m_roomListProperties
                .Select(name => (GameDBDepartmentRoomRequirement[])GetRoomListProperty(name).GetValue(department, null))
                .Where(rooms => rooms != null)
                .SelectMany(rooms => rooms)
                .Where(room => (room.RoomDatabaseEntryRef != null) && (room.RoomDatabaseEntryRef.Entry != null))
                .Select(room => room.RoomDatabaseEntryRef.Entry);
        }

        private static void RemoveRoomTypes(GameDBDepartment department, List<GameDBRoomType> roomTypes)
        {
            foreach (string name in m_roomListProperties)
            {
                PropertyInfo property = GetRoomListProperty(name);
                GameDBDepartmentRoomRequirement[] rooms = (GameDBDepartmentRoomRequirement[])property.GetValue(department, null);

                if (rooms != null)
                {
                    property.GetSetMethod(true).Invoke(department, new object[] { rooms.Where(r => (r.RoomDatabaseEntryRef == null) || (!roomTypes.Contains(r.RoomDatabaseEntryRef.Entry))).ToArray() });
                }
            }
        }

        private static PropertyInfo GetRoomListProperty(string name)
        {
            return typeof(GameDBDepartment).GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
    }
}
