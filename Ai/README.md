# Ai

English | [Русский](README.ru.md)

Unit AI on LeoEcsProto. Every frame, planners decide whether the agent needs their action and write a priority into the plan. Actions with a priority above zero are turned on, and their systems do the work: move the agent to a target or use an ability.

The list of actions is set in `AiConfigurationAsset`. Which of them a given unit can use, and with what settings, is set in `AiAgentConfigurationAsset`.

## Contents

| Type | Folder | Purpose |
|---|---|---|
| `AIFeature` | root | The feature. Initializes planners from `AiConfigurationAsset` and registers the systems |
| `AiConfigurationAsset` | `Configurations` | Shared list of actions. Each `AiActionData` holds a name, a planner (`IAiPlannerSystem`) and an action system (`IAiActionSystem`). The element index is the action id |
| `AiAgentConfigurationAsset` | `Configurations` | Planner converters for a unit type, each with an action id and its settings |
| `AiAgentActionId` | `Configurations` | Action id, picked in the inspector from the `AiConfiguration` list |
| `AiAgentConverter` | `Converters` | Adds `AiSensorComponent`, loads the agent config through Addressables, adds planner components |
| `AiAgentComponent` | `Components` | Available actions, the frame plan with priorities, enabled actions |
| `AiAgentSelfControlComponent` | `Components` | The AI does not replan this agent, it is controlled by hand. For debugging |
| `AiDefaultActionComponent` | `Components` | Fallback action with a constant priority |

## Built-in actions

They live in the `Ai.Variants` assembly.

### Move to target

Folder `MoveToTarget`. Planners add movement goals to `MoveToGoalComponent`, and the goal with the highest priority wins.

| Agent setting | Where it leads |
|---|---|
| `MoveByCategoryComponent` | To the nearest visible enemy of the given categories. If the agent has `TargetAnchorComponent` from TargetSelection, distance is measured from that point, for example the post the agent guards |
| `MoveByPoiComponent` | Through unvisited points of interest of its category (`MoveToPoiComponent` on the point) |
| `MoveByRangeComponent` | Back to the center when the agent goes beyond the radius |
| `MoveByAgroComponent` | To whoever provoked the agent |

`MoveToTargetAiSystem` sends the NavMeshAgent to the chosen point and stops it within 0.5 m. It does not set rotation, so while moving the agent faces along its path.

`MoveToTargetActionComponent.Target` and `MovementPointSelfRequest.Target` store whom the agent is moving to, when the point is the position of an enemy or a point of interest. Movement itself does not read this field. It is there for systems that need to know the target of the move.

### Use ability

Folder `ActivateAbility`.

| Agent setting | When it fires |
|---|---|
| `AbilityByDefaultComponent` | As soon as a suitable target is within the ability radius. Slots are checked in order |
| `AbilityByRangeComponent` | When the target is inside a ring, between the minimum distance and the radius |

While the ability is on cooldown, the target is kept in `AbilityActionActiveTargetComponent` as long as it is alive, visible and in range. `ActivateAbilityActionSystem` uses the ability when it is active and the cooldown has passed.

## System order

```
Planners, in the order of the AiConfiguration list
AiPlanningSystem                      turns on actions with a priority above zero
AiUpdatePlanningActionsStatusSystem   removes components of disabled actions
Action systems, in the same order
AiCleanUpPlanningDataSystem           resets priorities and action components
```

`MoveToTargetActionComponent` and `ActivateAbilityActionComponent` live for one AI pass. They are gone in the next frame.

## Setup

1. Create an `AiConfigurationAsset` and fill in the list of actions.
2. Add `Ai Feature` to a feature group after TargetSelection, NavMeshMovement and Ability, and assign the config.
3. Create an `AiAgentConfigurationAsset` for a unit type and add planner converters with action ids.
4. Put `AiAgentConverter` on the prefab with a reference to the agent config. The config loads asynchronously, so the AI starts one frame after loading.

## Limitations

`AiPlanningSystem` turns on every action with a priority above zero, so in one frame an agent can both move and attack. Picking only the highest priority action exists in the code (`MaxPriorityPlanning`) but is not used. If a unit has to stand still while attacking, the system that controls its movement has to handle that.

Target search skips entities with `TargetHiddenComponent` from TargetSelection, and a held ability target is released. The mark is set by whichever feature hides the target, for example invisibility.

The action id is the index in `AiConfiguration`. If you reorder or remove a list element, agent ids shift. The converter skips a planner whose id is outside the list and logs an error.
