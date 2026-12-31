using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace com.KTLOT.Config.InputActions
{
    [System.Serializable]
    public class DirectionalIconMapping
    {
        public string upIconPC;
        public string upIconXbox;
        public string upIconPlayStation;

        public string downIconPC;
        public string downIconXbox;
        public string downIconPlayStation;

        public string leftIconPC;
        public string leftIconXbox;
        public string leftIconPlayStation;

        public string rightIconPC;
        public string rightIconXbox;
        public string rightIconPlayStation;

        public string GetIconName(Direction direction, Platform platform)
        {
            return (direction, platform) switch
            {
                (Direction.Up, Platform.PC) => upIconPC,
                (Direction.Up, Platform.Xbox) => upIconXbox,
                (Direction.Up, Platform.PlayStation) => upIconPlayStation,

                (Direction.Down, Platform.PC) => downIconPC,
                (Direction.Down, Platform.Xbox) => downIconXbox,
                (Direction.Down, Platform.PlayStation) => downIconPlayStation,

                (Direction.Left, Platform.PC) => leftIconPC,
                (Direction.Left, Platform.Xbox) => leftIconXbox,
                (Direction.Left, Platform.PlayStation) => leftIconPlayStation,

                (Direction.Right, Platform.PC) => rightIconPC,
                (Direction.Right, Platform.Xbox) => rightIconXbox,
                (Direction.Right, Platform.PlayStation) => rightIconPlayStation,

                _ => string.Empty
            };
        }
    }

    [System.Serializable]
    public class InputActionIconMapping
    {
        public string actionName;
        public string pcIconName;
        public string xboxIconName;
        public string playstationIconName;
        public string label;
        public int order;
    }

    [System.Serializable]
    public class StickActionMapping
    {
        public string actionName;
        public DirectionalIconMapping directionalMapping = new DirectionalIconMapping();
        public string label;
        public int order;
    }

    [System.Serializable]
    public class ActionMapIconConfig
    {
        public string mapName;
        public List<InputActionIconMapping> buttonActions = new List<InputActionIconMapping>();
        public List<StickActionMapping> stickActions = new List<StickActionMapping>();
    }

    [CreateAssetMenu(fileName = "InputActionIconConfig", menuName = "TKR/Input Action Icon Config")]
    public class InputActionIconConfig : ScriptableObject
    {
        [SerializeField]
        public InputActionAsset inputActionsAsset;

        [SerializeField]
        public List<ActionMapIconConfig> actionMaps = new List<ActionMapIconConfig>();

        public string GetIconName(string mapName, string actionName, Platform platform)
        {
            var actionMap = actionMaps.Find(m => m.mapName == mapName);
            if (actionMap == null)
                return string.Empty;

            var mapping = actionMap.buttonActions.Find(m => m.actionName == actionName);
            if (mapping == null)
                return string.Empty;

            return platform switch
            {
                Platform.PC => mapping.pcIconName,
                Platform.Xbox => mapping.xboxIconName,
                Platform.PlayStation => mapping.playstationIconName,
                _ => string.Empty
            };
        }

        public string GetStickIconName(string mapName, string actionName, Direction direction, Platform platform)
        {
            var actionMap = actionMaps.Find(m => m.mapName == mapName);
            if (actionMap == null)
                return string.Empty;

            var mapping = actionMap.stickActions.Find(m => m.actionName == actionName);
            if (mapping == null)
                return string.Empty;

            return mapping.directionalMapping.GetIconName(direction, platform);
        }

        public string GetLabel(string mapName, string actionName, out bool isStick) {
            var actionMap = actionMaps.Find(m => m.mapName == mapName);
            if (actionMap == null)
            {
                isStick = false;
                return string.Empty;
            }

            isStick = actionMap.stickActions.Exists(m => m.actionName == actionName);

            return actionMap.buttonActions.Find(m => m.actionName == actionName)?.label ??
                   actionMap.stickActions.Find(m => m.actionName == actionName)?.label ?? string.Empty;
        }

        public int GetOrder(string mapName, string actionName) {
            var actionMap = actionMaps.Find(m => m.mapName == mapName);
            if (actionMap == null)
                return -1;

            return actionMap.buttonActions.Find(m => m.actionName == actionName)?.order ??
                   actionMap.stickActions.Find(m => m.actionName == actionName)?.order ?? -1;
        }

        public void RefreshFromInputActions()
        {
            if (inputActionsAsset == null)
                return;

            var currentActionMaps = new Dictionary<string, ActionMapIconConfig>();
            foreach (var map in actionMaps)
            {
                currentActionMaps[map.mapName] = map;
            }

            actionMaps.Clear();

            foreach (var sourceMap in inputActionsAsset.actionMaps)
            {
                var newActionMap = new ActionMapIconConfig { mapName = sourceMap.name };

                if (currentActionMaps.TryGetValue(sourceMap.name, out var existingMap))
                {
                    var existingButtonDict = new Dictionary<string, InputActionIconMapping>();
                    var existingStickDict = new Dictionary<string, StickActionMapping>();

                    foreach (var btn in existingMap.buttonActions)
                        existingButtonDict[btn.actionName] = btn;

                    foreach (var stick in existingMap.stickActions)
                        existingStickDict[stick.actionName] = stick;

                    foreach (var action in sourceMap.actions)
                    {
                        bool isStickAction = action.expectedControlType == "Vector2" ||
                                            action.name.Contains("Move") ||
                                            action.name.Contains("Look");

                        if (isStickAction)
                        {
                            if (existingStickDict.TryGetValue(action.name, out var existingStick))
                            {
                                newActionMap.stickActions.Add(existingStick);
                            }
                            else
                            {
                                newActionMap.stickActions.Add(new StickActionMapping
                                {
                                    actionName = action.name,
                                    directionalMapping = new DirectionalIconMapping()
                                });
                            }
                        }
                        else
                        {
                            if (existingButtonDict.TryGetValue(action.name, out var existingButton))
                            {
                                newActionMap.buttonActions.Add(existingButton);
                            }
                            else
                            {
                                newActionMap.buttonActions.Add(new InputActionIconMapping
                                {
                                    actionName = action.name,
                                    pcIconName = string.Empty,
                                    xboxIconName = string.Empty,
                                    playstationIconName = string.Empty
                                });
                            }
                        }
                    }
                }
                else
                {
                    foreach (var action in sourceMap.actions)
                    {
                        bool isStickAction = action.expectedControlType == "Vector2" ||
                                            action.name.Contains("Move") ||
                                            action.name.Contains("Look");

                        if (isStickAction)
                        {
                            newActionMap.stickActions.Add(new StickActionMapping
                            {
                                actionName = action.name,
                                directionalMapping = new DirectionalIconMapping()
                            });
                        }
                        else
                        {
                            newActionMap.buttonActions.Add(new InputActionIconMapping
                            {
                                actionName = action.name,
                                pcIconName = string.Empty,
                                xboxIconName = string.Empty,
                                playstationIconName = string.Empty
                            });
                        }
                    }
                }

                actionMaps.Add(newActionMap);
            }
        }
    }

    public enum Platform
    {
        PC,
        Xbox,
        PlayStation
    }

    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }
}
