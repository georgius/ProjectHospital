using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;

namespace ModAdvancedGameChanges.Helpers
{
    public static class ProcedureScriptHelper
    {
        /// <summary>
        /// Gets the object the character sits on, or <c>null</c> when the character is not sitting.
        /// </summary>
        public static TileObject GetSittingObject(Entity character)
        {
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();

            if ((walkComponent == null) || (walkComponent.m_state.m_objectSittingOn == null) || (!walkComponent.m_state.m_objectSittingOn.CheckEntity()))
            {
                return null;
            }

            return walkComponent.m_state.m_objectSittingOn.GetEntity();
        }

        /// <summary>
        /// Gets the object the character sits on when it has the tag, otherwise <c>null</c>.
        /// Only returns an object when the character finished sitting down (walk component is not busy).
        /// </summary>
        public static TileObject GetSittingObjectWithTag(Entity character, string tag)
        {
            if (character.GetComponent<WalkComponent>().IsBusy())
            {
                return null;
            }

            TileObject sittingObject = ProcedureScriptHelper.GetSittingObject(character);

            return ((sittingObject != null) && sittingObject.HasTag(tag) && (!sittingObject.IsBroken())) ? sittingObject : null;
        }

        /// <summary>
        /// Chooses the rest object. When the character already sits on a rest object (e.g. it stayed sitting
        /// after previous free time), it is reused and the character goes directly to <paramref name="sitState"/>.
        /// Otherwise the closest free rest object is chosen and the character walks to it (standing up first when sitting).
        /// </summary>
        /// <param name="canStay">Checks if the character can rest on the object, on which it already sits. When not specified, every rest object is accepted.</param>
        /// <returns><c>false</c> when no rest object is available.</returns>
        public static bool ChooseRestObject(ProcedureScript instance, int equipmentIndex, string goingState, string sitState, Func<ProcedureScript, string, TileObject> getClosestFreeObject, Func<Entity, TileObject, bool> canStay = null)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            TileObject sittingObject = ProcedureScriptHelper.GetSittingObjectWithTag(mainCharacter, Tags.Vanilla.Rest);
            if ((sittingObject != null) && ((canStay == null) || canStay(mainCharacter, sittingObject)))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, already sitting on rest object, staying");

                instance.m_stateData.m_procedureScene.m_equipment[equipmentIndex] = sittingObject;
                mainCharacter.GetComponent<UseComponent>().ReserveObject(sittingObject);
                instance.SwitchState(sitState);

                return true;
            }

            instance.m_stateData.m_procedureScene.m_equipment[equipmentIndex] = getClosestFreeObject(instance, Tags.Vanilla.Rest);

            if (instance.m_stateData.m_procedureScene.m_equipment[equipmentIndex] != null)
            {
                instance.MoveCharacter(mainCharacter, instance.GetEquipment(equipmentIndex).GetDefaultUsePosition(), instance.GetEquipment(equipmentIndex).GetFloorIndex());
                instance.SwitchState(goingState);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Sends the character to sit on the object. When the character already sits on it, nothing happens
        /// (no stand up / sit down cycle). Either way wait for <c>!WalkComponent.IsBusy()</c> before the next step.
        /// </summary>
        /// <returns><c>true</c> when the character already sat on the object.</returns>
        public static bool GoSitOrStay(Entity character, TileObject objectToSitOn, MovementType movementType = MovementType.WALKING)
        {
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();

            if (walkComponent.IsSittingOn(objectToSitOn) && (!walkComponent.IsBusy()))
            {
                return true;
            }

            if (!walkComponent.IsWalkingTo(objectToSitOn))
            {
                walkComponent.GoSit(objectToSitOn, movementType);
            }

            return false;
        }

        /// <summary>
        /// Plays the looping sitting animation of the chair (as vanilla <c>WalkComponent.PostLoad</c>), when the character sits on it.
        /// Script-controlled characters keep the last animation for a long time; a non-looping one (e.g. <c>sit_idle</c> queued after typing)
        /// is saved with time past its end and after loading the game the character is drawn standing.
        /// </summary>
        public static void RestoreSittingAnimation(Entity character, TileObject chair)
        {
            WalkComponent walkComponent = character?.GetComponent<WalkComponent>();

            if ((chair == null) || (walkComponent == null) || (!walkComponent.IsSittingOn(chair)) || walkComponent.IsBusy() || walkComponent.m_state.m_lying)
            {
                return;
            }

            string[] animations = chair.m_state.m_gameDBObject.Entry.DefaultUseAnimations;
            string animation = ((animations != null) && (animations.Length > 0)) ? animations[0] : Animations.Vanilla.SitIdle;

            character.GetComponent<AnimModelComponent>().PlayAnimation(character.GetComponent<Behavior>().GetSpecificAnimation(animation), true);
        }

        /// <summary>
        /// Releases the specified tile object if it is currently reserved by the character.
        /// </summary>
        /// <param name="character">The character that may own the tile object.</param>
        /// <param name="tileObject">The tile object to release.</param>
        public static void ReleaseObject(Entity character, TileObject tileObject)
        {
            if ((tileObject != null) && (tileObject.User == character))
            {
                tileObject.User = null;
            }
        }
    }
}
