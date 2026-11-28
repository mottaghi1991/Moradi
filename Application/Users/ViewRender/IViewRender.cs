namespace Application.Users
{
    public interface IViewRender
    {
        string RenderToStringAsync(string viewName, object model);

    }
}