namespace Application.Legacy.Extensions;

public interface IViewRenderService
{
    string RenderToStringAsync(string viewName, object model);
}
