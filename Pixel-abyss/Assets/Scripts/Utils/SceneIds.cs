using System;

public static class SceneIds
{
    public const string MainMenu = "MainMenu";
    public const string Settings = "Settings";
    public const string Credits = "Credits";
    public const string DeveloperRoom = "DeveloperRoom";

    public const string Level01 = "Level_01";
    public const string Level02 = "Level_02";
    public const string Level03 = "Level_03";
    public const string Level04 = "Level_04";
    public const string Level05 = "Level_05";
    public const string Level06 = "Level_06";
    public const string Level07 = "Level_07";
    public const string Level08 = "Level_08";
    public const string Level09 = "Level_09";
    public const string Level10 = "Level_10";

    public const string LevelPrefix = "Level_";

    public static readonly string[] SequentialGameplayScenes =
    {
        Level01,
        Level02,
        Level03,
        Level04,
        Level05,
        Level06,
        Level07,
        Level08,
        Level09,
        Level10
    };

    public static bool IsMenuScene(string sceneName)
    {
        return sceneName == MainMenu ||
               sceneName == Settings ||
               sceneName == Credits ||
               sceneName == DeveloperRoom;
    }

    public static bool IsGameplayScene(string sceneName)
    {
        return (!string.IsNullOrEmpty(sceneName) &&
                sceneName.StartsWith(LevelPrefix, StringComparison.Ordinal));
    }
}
