namespace AddresablesSceneHandling
{
    public enum SceneTransitionStyle
    {
        LoadingScene = 0,
        ScreenFader = 1,
        DirectInstant = 2,
        None = 3
    }

    /// <summary>
    /// Type of visual representation used for the loading screen: Additive Scene or UI Prefab on Canvas.
    /// </summary>
    public enum LoadingVisualType
    {
        Scene = 0,
        Prefab = 1
    }
}
