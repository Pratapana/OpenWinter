# 飞行（分叉新增）

原版引擎没有飞行；本分叉加了一个最小的飞行系统，最先给彩虹侍者的虹色羽翼用。（英文版：`FLIGHT.md`）

- **状态**：生物的区域变数 `OW_FLY` 是离地高度，单位分米（`20` = 2 米）；0 或没设 = 在地面。由脚本设定和清除。死亡的生物不飞。
- **移动**：飞行者用 `Walkmesh.Flying`——飞行者看到的地面：水面、岩浆、无底坑算地面（surfacemat 的 `IsWater`、`Lava`、`BottomlessPit`），摆设（placeable）的占地不挡路；墙、Nonwalk 面和关着的门照样挡。一步最多跨 `CreatureRules.FlyStep`（4 米）的高低差。寻路也有对应的飞行者版本（`Area.PathfinderFor(..., fly: true)`）。
- **高度**：`Position` 仍是地面的高度，所以寻路、距离、视线等所有读它的东西都不变。`Creature.FlightAltitude` 以每秒 2 米向飞行高度升降；发给客户端的是 `Position` 加上它（生成与更新讯息，`GameServer.Shown`），飞在空中时 `Surface` 为 0（没有脚步声）。
- **战斗**（PnP 规则；`OW_RULES_CLASSIC=1` 时保持平面）：距离算上两个生物的高度差（`ForkClassRules.VerticalGap`，并入 `CombatSystem.Distance2`），所以地面的近战够不到头顶的飞行者，飞行者也打不到下面的地面目标；同高度的两个飞行者照常交手。远程（射程 40 米）与法术不受影响。目标在上方够不到时，地面的攻击者不再往前凑。虹色羽翼飞 3 米（约 10 尺）。
- **没做**：没有翅膀或悬停动画；飞行者没办法「俯冲」近战；没确认客户端在玩家飞行时的镜头与点击移动；寻路自己的步高上限（0.9 米）还是行走者的。
- 测试：`FlightTests`。
