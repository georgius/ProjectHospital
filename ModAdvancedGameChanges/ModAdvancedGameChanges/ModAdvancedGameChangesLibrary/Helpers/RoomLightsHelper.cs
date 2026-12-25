using Lopital;
using ModAdvancedGameChanges.Constants;
using System;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Lights of rooms. Vanilla lights a room only while somebody is in it, in day and in night.
    /// Option AGC_OPTION_NO_LIGHTS_DAY: in daylight no room is lit because of somebody in it,
    /// the light is not needed and it blinks when people come and leave.
    /// Option AGC_OPTION_LIGHTS_RAIN: lights of rooms are not removed in daylight while it is raining.
    /// Option AGC_OPTION_LIGHTS_PUBLIC_AREAS: when lights are used (night shift, rain with the option above), corridors, waiting rooms and receptions
    /// are lit all the time, the same way as a room with somebody in it. Closed departments are excluded.
    /// </summary>
    public static class RoomLightsHelper
    {
        /// <summary>
        /// Light level of a room with somebody in it (see <see cref="Room.UpdateLightLevel"/>).
        /// </summary>
        private const int LightLevel = 255;

        // full daylight, the same hours as in MapRenderer.SetDayTimeParameters (they do not depend on shifts)
        private const float DaylightStart = 7f;
        private const float DaylightEnd = 19f;

        /// <summary>
        /// Checks if the room should be lit now, also when nobody is in it.
        /// </summary>
        public static bool HasPublicAreaLights(Room room)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (!ViewSettingsPatch.m_lightsPublicAreas[SettingsManager.Instance.m_viewSettings].m_value)
                || (DayTime.Instance == null)
                || ((DayTime.Instance.GetShift() != Shift.NIGHT) && (!RoomLightsHelper.HasRainLights())))
            {
                return false;
            }

            GameDBRoomType roomType = room.m_roomPersistentData.m_roomType.Entry;
            if ((roomType == null)
                || ((!roomType.HasTag(Tags.Vanilla.Corridor))
                    && (!roomType.HasTag(Tags.Vanilla.WaitingRoom))
                    && (!roomType.HasTag(Tags.Vanilla.NurseReception))))
            {
                return false;
            }

            Department department = (room.m_roomPersistentData.m_department != null) ? room.m_roomPersistentData.m_department.GetEntity() : null;

            return (department == null) || (!department.IsClosed());
        }

        /// <summary>
        /// Changes the light level computed by vanilla: adds lights of public areas, removes the light of somebody in the room in daylight.
        /// Light of objects in the room is not changed.
        /// </summary>
        public static void ChangeLightLevel(Room room)
        {
            int[] lightLevel = room.m_roomPersistentData.m_lightLevel;

            if (RoomLightsHelper.HasPublicAreaLights(room))
            {
                for (int i = 0; i < lightLevel.Length; i++)
                {
                    lightLevel[i] = Math.Max(lightLevel[i], RoomLightsHelper.LightLevel);
                }
            }
            else if (RoomLightsHelper.IsLightRemoved() && (room.m_roomPersistentData.m_characterLightTimer > 0f))
            {
                // the same value as added by vanilla
                int characterLight = (int)(255f * Math.Min(1f, room.m_roomPersistentData.m_characterLightTimer));

                for (int i = 0; i < lightLevel.Length; i++)
                {
                    lightLevel[i] = Math.Max(0, lightLevel[i] - characterLight);
                }
            }
        }

        /// <summary>
        /// Computes the light level again when the light should be turned on or off
        /// (start or end of night shift, daylight or rain, changed options, closed or opened department).
        /// </summary>
        public static void UpdateLights(Room room)
        {
            bool lit = (room.m_roomPersistentData.m_lightLevel[0] >= RoomLightsHelper.LightLevel);
            bool publicAreaLights = RoomLightsHelper.HasPublicAreaLights(room);
            bool lightRemoved = RoomLightsHelper.IsLightRemoved();
            float characterLightTimer = room.m_roomPersistentData.m_characterLightTimer;

            bool turnOn = (!lit) && (publicAreaLights || ((!lightRemoved) && (characterLightTimer >= 1f)));

            // when the timer is between 0 and 1, the light is fading and vanilla updates it
            bool turnOff = lit && (!publicAreaLights) && (lightRemoved || (characterLightTimer <= 0f));

            if (turnOn || turnOff)
            {
                room.UpdateLightLevel(Hospital.Instance.m_floors[room.GetFloorIndex()]);
            }
        }

        /// <summary>
        /// Checks if lights of rooms are used now because of rain.
        /// </summary>
        private static bool HasRainLights()
        {
            return ViewSettingsPatch.m_lightsRain[SettingsManager.Instance.m_viewSettings].m_value && DayTime.Instance.IsRaining();
        }

        /// <summary>
        /// Checks if lights of rooms are removed now, because it is daylight without rain lights.
        /// </summary>
        private static bool IsLightRemoved()
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (!ViewSettingsPatch.m_noLightsDay[SettingsManager.Instance.m_viewSettings].m_value)
                || (DayTime.Instance == null)
                || RoomLightsHelper.HasRainLights())
            {
                return false;
            }

            float time = DayTime.Instance.GetDayTimeHours();
            return (time >= RoomLightsHelper.DaylightStart) && (time <= RoomLightsHelper.DaylightEnd);
        }
    }
}
