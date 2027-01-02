using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Radiology on-call room (<see cref="RoomTypes.Mod.RadiologyOnCallRoom"/>) employs lab specialists, one at each desk.
    /// Vanilla allows only one employee per shift in any radiology room (assigning, hiring, finding a workspace),
    /// so those checks have to skip the on-call room and also the nurses station (<see cref="RadiologyNursesStationHelper"/>).
    /// </summary>
    public static class RadiologyOnCallRoomHelper
    {
        public static bool IsRadiologyOnCallRoom(Room room)
        {
            return (room != null) && IsRadiologyOnCallRoom(room.m_roomPersistentData.m_roomType.Entry);
        }

        public static bool IsRadiologyOnCallRoom(GameDBRoomType roomType)
        {
            return ViewSettingsPatch.m_enabled
                && (roomType != null)
                && (roomType == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Mod.RadiologyOnCallRoom));
        }

        /// <summary>
        /// Inserted after <c>room.m_roomPersistentData.m_department.GetEntity().GetDepartmentType()</c> in vanilla
        /// "one employee per shift in a radiology room" checks: the radiology on-call room and nurses station don't count as a radiology room.
        /// </summary>
        public static GameDBDepartment GetDepartmentTypeForSingleEmployeeCheck(GameDBDepartment departmentType, Room room)
        {
            return (IsRadiologyOnCallRoom(room) || RadiologyNursesStationHelper.IsRadiologyNursesStation(room)) ? null : departmentType;
        }

        /// <summary>
        /// Finds the vanilla check
        /// <code>room.m_roomPersistentData.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry&lt;GameDBDepartment&gt;("DPT_RADIOLOGY")</code>
        /// and passes the department type through <see cref="GetDepartmentTypeForSingleEmployeeCheck"/>, loading the same room again.
        /// </summary>
        public static IEnumerable<CodeInstruction> SkipRadiologyOnCallRoomInSingleEmployeeCheck(IEnumerable<CodeInstruction> instructions, string methodName)
        {
            CodeMatcher matcher = new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(instruction => instruction.IsLdloc() || instruction.IsLdarg()),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Room), nameof(Room.m_roomPersistentData))),
                    new CodeMatch(OpCodes.Ldflda, AccessTools.Field(typeof(RoomPersistentData), nameof(RoomPersistentData.m_department))),
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(EntityIDPointer<Department>), nameof(EntityIDPointer<Department>.GetEntity))),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Department), nameof(Department.GetDepartmentType))),
                    new CodeMatch(OpCodes.Call, AccessTools.PropertyGetter(typeof(Database), nameof(Database.Instance))),
                    new CodeMatch(OpCodes.Ldstr, Departments.Vanilla.Radiology))
                .ThrowIfInvalid($"{methodName}: radiology room department check not found");

            // same opcode and operand as the room load, without its labels
            CodeInstruction loadRoom = new CodeInstruction(matcher.Opcode, matcher.Operand);

            return matcher
                .Advance(5)
                .Insert(
                    loadRoom,
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(RadiologyOnCallRoomHelper), nameof(GetDepartmentTypeForSingleEmployeeCheck))))
                .InstructionEnumeration();
        }
    }
}
