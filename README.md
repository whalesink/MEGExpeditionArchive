# M.E.G. 探索行动档案库

《Escape the Backrooms》Windows 存档管理器。在这套 M.E.G. 档案库里，每份存档代表一次探索行动，记录队员、装备和层级进度。使用 .NET 10、WPF 和 WPF-UI 4.3.0，界面为简体中文，关卡保留英文名。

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

使用 Windows 和 .NET 10 或更高版本 SDK。在项目根目录执行以下命令。

```powershell
dotnet build MEGExpeditionArchive.slnx -c Release
dotnet run --project Tests
dotnet run --project MEGExpeditionArchive.csproj
```

可选设置环境变量 `ETB_SAMPLE_FOLDER` 为包含 MAINSAVE 和多人存档的文件夹，在临时副本上验证真实数据。设置 `ETB_PREVIEWS` 为截图输出目录会在交互式桌面运行 WPF 窗口测试。测试使用生成的演示数据截图。

## 素材与参考

应用徽章参考 [The Beginning Of The M.E.G.](https://backrooms-wiki.wikidot.com/the-beginning-of-the-m-e-g) 中的展翼鹰与立方体图案重新绘制。运行 `pwsh -STA -File tools/New-Insignia.ps1` 可重新生成多尺寸图标。
