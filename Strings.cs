using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;

namespace MEGExpeditionArchive;

public sealed class DifficultyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        Strings.Ui.Difficulty((string)value);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

// Give every label its own binding source, independent of the save being edited.
public sealed class LocExtension : Binding
{
    public LocExtension(string property) : base(property)
    {
        Source = Strings.Ui;
        Mode = BindingMode.OneWay;
    }
}

public sealed class Strings : INotifyPropertyChanged
{
    public static Strings Ui { get; } = new();
    private bool chinese;
    public event PropertyChangedEventHandler? PropertyChanged;

    internal void SetLanguage(bool useChinese)
    {
        if (useChinese == chinese) return;
        chinese = useChinese;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    private string Pick(string english, string simplifiedChinese) => chinese ? simplifiedChinese : english;

    public string ArchiveTitle => Pick("M.E.G. Expedition Archive", "M.E.G. 探索行动档案库");
    public string Archive => Pick("Expedition Archive", "探索行动档案库");
    public string Settings => Pick("Settings", "设置");
    public string Theme => Pick("Theme", "主题");
    public string System => Pick("Use system setting", "跟随系统");
    public string Light => Pick("Light", "浅色");
    public string Dark => Pick("Dark", "深色");
    public string Language => Pick("Language", "语言");
    public string NewSave => Pick("New save", "新建存档");
    public string Backups => Pick("Backups", "备份目录");
    public string ChooseFolder => Pick("Select folder", "选择目录");
    public string SaveFolder => Pick("Save folder", "存档目录");
    public string Searching => Pick("Searching…", "正在查找…");
    public string Search => Pick("Search saves or levels", "搜索存档或关卡");
    public string Modified => Pick("Last modified", "最近修改");
    public string Created => Pick("Date created", "最近创建");
    public string SaveName => Pick("Save name", "存档名称");
    public string Refresh => Pick("Refresh (F5)", "刷新 (F5)");
    public string MySaves => Pick("My saves", "我的存档");
    public string Browse => Pick("Select game or save folder", "选择游戏或存档目录");
    public string DeleteSave => Pick("Delete save", "删除存档");
    public string ConfirmDelete => Pick("Delete this save?", "确定删除此存档？");
    public string Cancel => Pick("Cancel", "取消");
    public string Delete => Pick("Delete", "确认删除");
    public string Editor => Pick("Save editor", "存档编辑器");
    public string TemplateHint => Pick("Start from the base template or copy all progress and player data from a save.", "选择基础模板或从现有存档复制全部进度和玩家数据");
    public string SaveChanges => Pick("Save changes", "保存更改");
    public string BackupHint => Pick("Return to the main menu before editing. Reload your save afterward. If changes don’t appear, restart the game. The original save and MAINSAVE.sav are backed up before writing.", "返回游戏主菜单（小退）即可。若更改未生效，再完全退出（大退）并重启游戏。写入前会自动备份原存档及 MAINSAVE.sav。");
    public string General => Pick("General", "基本信息");
    public string NameHint => Pick("Enter a save name", "输入存档名称");
    public string DifficultyLabel => Pick("Difficulty", "游戏难度");
    public string CurrentLevel => Pick("Current level", "当前关卡");
    public string Players => Pick("Players & inventory", "玩家与物品");
    public string AddPlayer => Pick("Add player", "添加玩家");
    public string Remove => Pick("Remove", "移除");
    public string NoPlayers => Pick("No players yet. Add one here or let the game create one when you first load the save.", "暂时没有玩家。可以添加玩家，也可以让游戏在首次进入时自动创建。");
    public string PlayerId => Pick("Player ID · Select a player or enter the full Steam ID_+_|EOS ID", "玩家 ID · 选择已有玩家或填写完整 Steam ID_+_|EOS ID");
    public string Sanity => Pick("Sanity", "理智值");
    public string Inventory => Pick("Inventory", "背包物品");
    public string ItemHint => Pick("Select an item or enter its in-game ID. Use None for an empty slot.", "选择物品或输入游戏内物品 ID。None 表示空槽。");
    public string Progress => Pick("Progress", "关卡进度");
    public string Rebuild => Pick("Rebuild for current level", "按当前关卡重建进度");
    public string MainEnding => Pick("Main ending", "完成主线");
    public string Fun => Pick("Unlock Fun", "解锁 Fun");
    public string Access => Pick("MEG access", "MEG 门禁");
    public string Power => Pick("MEG power", "MEG 供电");
    public string Security => Pick("MEG security", "MEG 安保");
    public string Level => Pick("Level", "关卡");
    public string Completed => Pick("Completed", "已完成");
    public string Hub => Pick("Unlock Hub", "解锁 Hub");
    public string Time => Pick("Time (s)", "用时 (秒)");
    public string Advanced => Pick("Advanced", "高级状态");
    public string JsonHint => Pick("Edit other save fields as JSON, including flags, counters, checkpoints and arrays. Remove a key to restore its default. Only edit hex: values if you know their binary format.", "其他游戏字段（JSON）。可编辑开关、计数、检查点和数组，删除键可恢复游戏默认值。复杂结构以 hex: 显示，请仅在了解格式时修改。");

    public string NoSaves => Pick("No game saves found", "未找到游戏存档");
    public string NoMatches => Pick("No matching saves", "没有匹配的存档");
    public string FolderTitle => Pick("Select the game installation folder or the SaveGames folder", "选择游戏安装目录或 SaveGames 存档目录");
    public string BackupInfo => Pick("The first time you save or delete, the archive backs up the game index and any original save file.", "首次保存或删除时会自动备份原文件和游戏索引。");
    public string NoBackups => Pick("No backups yet", "暂无备份");
    public string EditSave => Pick("Edit save", "编辑存档");
    public string CreateSave => Pick("Create save", "创建存档");
    public string BaseTemplate => Pick("Base template  ·  Level 0", "基础模板  ·  Level 0");
    public string CopySuffix => Pick(" - Copy", " - 副本");
    public string SwitchPrompt => Pick("Switching templates will discard your edits. Continue?", "切换模板将重置本次编辑，是否继续？");
    public string SwitchTemplate => Pick("Switch template", "切换模板");
    public string AutoHint => Pick("The base template generates progress for the selected level. Choose a level before adjusting completion and unlocks.", "基础模板会随关卡选择生成进度。请先选定关卡，再微调通关与解锁状态。");
    public string ManualHint => Pick("Changing levels keeps existing progress. To unlock earlier levels, rebuild progress on the Progress tab.", "切换关卡会保留原有进度。如需同步解锁前置关卡，请在“关卡进度”中重建。");
    public string RebuildPrompt => Pick("Rebuilding replaces level completion, Hub unlocks, times and dropped items. It also adjusts MEG and main story flags. Continue?", "重建将替换各关卡的通关、Hub、用时和关卡内掉落物记录，并调整 MEG 和主线状态。继续吗？");
    public string RebuildTitle => Pick("Rebuild progress", "重建进度");
    public string InvalidTime => Pick("Check the time entered for each level.", "请检查关卡用时。");
    public string UnknownPlayer => Pick("No player matches this Steam ID. Enter the full Steam ID_+_|EOS ID.", "未识别到此 Steam ID 对应的玩家，请填写完整的 Steam ID_+_|EOS ID。");
    public string CannotComplete => Pick("Could not complete the operation", "无法完成操作");
    public string BadFolder => Pick("Select the game folder containing Backrooms.exe or the SaveGames folder containing your saves.", "请选择包含 Backrooms.exe 的游戏安装目录，或存档所在的 SaveGames 文件夹。");
    public string MissingPlayer => Pick("Enter a player ID.", "请填写玩家 ID。");
    public string InvalidSanity => Pick("Sanity must be between 0 and 100.", "理智值应在 0 到 100 之间。");
    public string NotProgress => Pick("Select a game progress save.", "请选择游戏进度存档。");
    public string DuplicatePlayer => Pick("Player IDs must be unique.", "玩家 ID 重复。");
    public string UnknownDifficulty => Pick("Unrecognized save difficulty.", "无法识别存档难度。");
    public string InvalidDifficulty => Pick("Invalid difficulty.", "无效难度。");
    public string BadLength => Pick("Invalid save data length.", "存档数据长度异常。");
    public string BadCount => Pick("Invalid collection size in the save.", "存档集合大小异常。");
    public string BadString => Pick("Damaged string in the save.", "存档字符串损坏。");
    public string UnknownData => Pick("Writing stopped because a save field contains unknown data.", "存档字段含未知数据，已停止写入。");
    public string UnsupportedMap => Pick("Maps with deleted entries are unsupported.", "不支持带删除记录的映射表。");
    public string BadFormat => Pick("This is not a supported UE4 GVAS save.", "不是支持的 UE4 GVAS 存档。");
    public string BadVersion => Pick("Unsupported save version.", "不支持此存档版本。");
    public string JsonObject => Pick("Enter a JSON object.", "请输入 JSON 对象。");
    public string WrongIndex => Pick("MAINSAVE.sav has the wrong save type.", "MAINSAVE.sav 类型不正确。");
    public string DuplicateIndex => Pick("The game index already uses this name and difficulty. Choose another name.", "此名称和难度已在游戏索引中使用，请更换名称。");
    public string MissingIndex => Pick("MAINSAVE.sav is missing. Start the game to create the save index.", "未找到 MAINSAVE.sav，请先进入游戏生成存档索引。");
    public string InvalidName => Pick("Enter a save name of 1–100 characters without invalid filename characters.", "请填写 1–100 字的存档名称，避免文件名禁用字符。");
    public string ExternalChange => Pick("A file changed outside the archive. Refresh and try again.", "存档已在外部改变，请刷新后重试。");
    public string InvalidIndex => Pick("A valid MAINSAVE.sav is required to update the game index safely.", "缺少有效的 MAINSAVE.sav，无法安全更新游戏索引。");
    public string DuplicateSave => Pick("A save with this name and difficulty already exists. No files were overwritten.", "已有同名同难度的存档，未覆盖。");

    public string Difficulty(string value) => chinese ? value switch
    {
        "Easy" => "简单",
        "Normal" => "普通",
        "Hard" => "困难",
        "Nightmare" => "噩梦",
        _ => value
    } : value;

    public string GameFolder(string path) => Pick($"Game folder    {path}", $"游戏目录    {path}");
    public string CreatedAt(DateTime time) => Pick($"Created {time:yyyy.MM.dd  HH:mm}", $"创建于 {time:yyyy.MM.dd  HH:mm}");
    public string CopyFrom(object entry) => Pick($"Copy of  ·  {entry}", $"复制自  ·  {entry}");
    public string DeleteDetails(string title) => Pick(
        $"“{title}” will be removed from the game and the archive. The save and game index will be backed up first.",
        $"“{title}”将从游戏和存档列表中移除。删除前会自动备份存档和索引。");
    public string ReadOnly(string error) => Pick($"Read-only · {error}", $"只读模式 · {error}");
    public string RestoreFailed(string dir, string error) => Pick(
        $"Automatic recovery failed. Check the backup in {dir}. {error}", $"自动恢复失败，请检查备份 {dir}。{error}");
    public string WrongType(string name) => Pick($"Type mismatch for field {name}.", $"字段 {name} 类型不匹配。");
    public string ManagedKey(string key) => Pick($"Cannot set {key} on the Advanced tab.", $"不可在高级状态中设置 {key}。");
    public string NullValue(string key) => Pick($"{key} cannot be null.", $"{key} 不能为空。");
    public string UnknownType(string key) => Pick($"Cannot determine the type of {key}.", $"无法判断 {key} 的字段类型。");
    public string HexRequired(string key) => Pick($"Use the hex: format for {key}.", $"{key} 应使用 hex: 格式。");
}
