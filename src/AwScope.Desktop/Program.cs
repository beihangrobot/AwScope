using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using AwAUI.UI;
using AwScope.Desktop;

return AwAppBuilder.Create()
#if DEBUG
    .UseDevToolsPanel()
#endif
    .RunApplication(new AwScopeApplication(), args);
