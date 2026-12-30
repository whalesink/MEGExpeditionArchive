<p align="center">
  <img src="Assets/MEG.png" width="112" height="112" alt="M.E.G. 探索行动档案库徽章">
</p>

# M.E.G. 探索行动档案库

[English](README.md) · [隐私声明](PRIVACY.md)

MEGExpeditionArchive 是《Escape the Backrooms》的 Windows 主题存档管理器，支持离线管理存档、调整关卡进度、编辑背包和自定义玩家数据。

## 档案库背景

> 小队穿过 Hub 后，无线电就沉寂了。最后一份报告里写着三名探索者、两支手电筒，还有一扇本应上锁的门。

在这座由玩家构想的 M.E.G. 档案库中，每份存档都是一次探索行动的报告。封面标记着小队最后抵达的层级，档案里记录着同行的队员、随身装备和剩余理智值。想从上次的岔路口改走另一条路，可以复制一份档案，保留原来的探索记录。

## 主题与语言

点击标题栏右上角的齿轮，可分别设置主题和语言。两项默认跟随 Windows。主题可选浅色或深色，系统显示语言为中文时默认使用简体中文，其他语言默认使用英文。手动选择会保存在本机。关卡名称和物品 ID 保留游戏原文。

## 使用

游戏运行时，**返回主菜单（小退）即可修改或更新存档**。保存后重新载入存档。若更改未生效，再完全退出游戏（大退）并重新启动。

1. 首次启动时扫描 Steam 库。标准存档位置为 `%LOCALAPPDATA%\EscapeTheBackrooms\Saved\SaveGames`。可在右下角选择包含 `Backrooms.exe` 的安装目录或直接选择存档副本目录。若安装目录下有带索引的 `EscapeTheBackrooms\Saved\SaveGames`，优先使用它。
2. 点击存档卡片可修改名称和难度，或二次确认删除。按 F5 刷新，Ctrl+F 搜索。日期取自文件系统创建时间，复制文件可能会改变该时间。
3. 新建时可以选择基础模板或现有存档。基础模板根据所选关卡生成进度。复制或修改已有存档时，切换关卡保留原进度，按需选择“按当前关卡重建进度”。重建会重置关卡内掉落物和用时。
4. 在“玩家与物品”中选取现有玩家标识，编辑理智值和背包。已有完整标识时可输入对应的 Steam ID。首次游戏也可留空玩家列表，让游戏自行初始化。背包空槽使用 `None`。
5. “高级状态”可修改其他根属性的 JSON。新增布尔、整数、小数、字符串分别对应 Bool、Int、Float、Str。复杂结构以原始十六进制保留，修改这些数据可能使游戏无法读取存档。

## 写入与恢复

- 识别 UE4 GVAS v2 的 `MULTIPLAYER_*` 和 `SINGLEPLAYER_*` 进度文件，更新 `MAINSAVE.sav` 的可见列表与显示名。缺失或无法解析索引时只读，请先在游戏内生成索引。
- 每次写入前检查文件是否已在外部改变，并在存档目录的 `.MEGExpeditionArchive` 子目录备份原文件与当时的索引。已有 `.ETBSaver` 备份目录时继续沿用，旧版保存的存档路径也会自动读取。写入使用同目录临时文件替换，多个文件无法一次性原子提交。请避免游戏或云同步同时写入。
- 如需撤销最近一次操作，请先将当前存档目录完整复制到别处。游戏仍在运行时，请在恢复期间停留在主菜单（小退）。若操作新建或重命名了文件，将新文件移出存档目录。将该次备份中的全部文件复制回原目录。较早的索引不包含之后新建的存档，请谨慎恢复。

## 构建和测试

项目使用 WPF 和 WPF-UI 4.3.0。请在 Windows 上安装 .NET 10 或更高版本 SDK。在项目根目录执行以下命令。

```powershell
dotnet build MEGExpeditionArchive.slnx -c Release
dotnet run --project Tests
dotnet run --project MEGExpeditionArchive.csproj
```

可选设置环境变量 `ETB_SAMPLE_FOLDER` 为包含 MAINSAVE 和多人存档的文件夹，在临时副本上验证真实数据。设置 `ETB_PREVIEWS` 为截图输出目录会在交互式桌面运行 WPF 窗口测试。测试使用生成的演示数据截图。

## 素材与参考

[应用徽章](Assets/MEG.ico)参考 [The Beginning Of The M.E.G.](https://backrooms-wiki.wikidot.com/the-beginning-of-the-m-e-g) 中的展翼鹰与立方体图案重新绘制。运行 `pwsh -STA -File tools/New-Insignia.ps1` 可重新生成多尺寸图标和 README 图片。游戏素材、关卡与物品数据和存档模板的说明见[第三方声明](THIRD-PARTY-NOTICES.txt)。
