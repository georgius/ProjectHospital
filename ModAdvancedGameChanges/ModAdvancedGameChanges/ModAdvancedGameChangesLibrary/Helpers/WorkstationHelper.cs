using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Computer used by a nurse or doctor for a hospitalized patient: free mobile workstation in the patient's room or own desk, the closer one.
    /// </summary>
    public static class WorkstationHelper
    {
        /// <summary>
        /// Finds the closest free mobile workstation in the room, <c>null</c> when there is none.
        /// </summary>
        public static TileObject FindFreeMobileWorkstation(Entity employee, Room room)
        {
            return (room == null)
                ? null
                : MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                    employee, null, employee.GetComponent<WalkComponent>().GetCurrentTile(), room, Tags.Vanilla.MobileWorkstation, AccessRights.STAFF);
        }

        /// <summary>
        /// Selects the free mobile workstation in the room when it is closer to the employee than own desk, otherwise own desk. Nothing is reserved.
        /// </summary>
        /// <param name="ownDesk">Own desk, <c>null</c> when it does not exist or can not be used now.</param>
        public static TileObject SelectCloser(Entity employee, Room room, TileObject ownDesk)
        {
            TileObject workstation = WorkstationHelper.FindFreeMobileWorkstation(employee, room);

            if (workstation == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, no free mobile workstation in patient's room, using own desk");
                return ownDesk;
            }

            float workstationDistance = WorkstationHelper.GetDistance(employee, workstation);
            float deskDistance = (ownDesk != null) ? WorkstationHelper.GetDistance(employee, ownDesk) : -1f;
            // negative distance = not accessible
            bool isCloser = (workstationDistance >= 0f) && ((deskDistance < 0f) || (workstationDistance < deskDistance));

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, using {(isCloser ? "mobile workstation" : "own desk")}, distance to mobile workstation {workstationDistance.ToString(CultureInfo.InvariantCulture)}, to own desk {deskDistance.ToString(CultureInfo.InvariantCulture)}");

            return isCloser ? workstation : ownDesk;
        }

        /// <summary>
        /// Selects employees with the shortest way to their targets, usually only one. Nobody is removed when there is no accessible target.
        /// </summary>
        /// <param name="getTarget">Gets the target of the employee, can return <c>null</c>.</param>
        public static List<Entity> SelectClosest(List<Entity> employees, Func<Entity, TileObject> getTarget)
        {
            if (employees.Count < 2)
            {
                return employees;
            }

            // negative distance = not accessible
            Dictionary<Entity, float> distances = employees
                .Select(e => new { Employee = e, Target = getTarget(e) })
                .Where(e => e.Target != null)
                .ToDictionary(e => e.Employee, e => WorkstationHelper.GetDistance(e.Employee, e.Target))
                .Where(d => d.Value >= 0f)
                .ToDictionary(d => d.Key, d => d.Value);

            if (distances.Count == 0)
            {
                return employees;
            }

            float shortest = distances.Values.Min();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"distances {string.Join(", ", distances.Select(d => d.Key.Name + " " + d.Value.ToString(CultureInfo.InvariantCulture)).ToArray())}");

            // difference smaller than one tile does not matter
            return employees.Where(e => distances.ContainsKey(e) && (distances[e] < (shortest + 1f))).ToList();
        }

        /// <summary>
        /// Gets the length of the way to the patient, negative when he/she is not accessible.
        /// </summary>
        public static float GetDistance(Entity employee, Entity patient)
        {
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
            WalkComponent patientWalkComponent = patient.GetComponent<WalkComponent>();

            return GridMap.GetInstance().GetDistance(
                walkComponent.GetFloorIndex(), walkComponent.GetCurrentTile(), patientWalkComponent.GetFloorIndex(), patientWalkComponent.GetCurrentTile(), AccessRights.STAFF);
        }

        /// <summary>
        /// Gets the length of the way to the object, negative when it is not accessible.
        /// </summary>
        public static float GetDistance(Entity employee, TileObject tileObject)
        {
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();

            return GridMap.GetInstance().GetDistance(
                walkComponent.GetFloorIndex(), walkComponent.GetCurrentTile(), tileObject.GetFloorIndex(), tileObject.m_state.m_position, AccessRights.STAFF);
        }
    }
}
