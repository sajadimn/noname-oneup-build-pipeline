public class BuildProblem
{
    public BuildProblem(string text, bool stopsBuild)
    {
        Text = text;
        StopsBuild = stopsBuild;
    }

    public string Text { get; }
    public bool StopsBuild { get; }
}
