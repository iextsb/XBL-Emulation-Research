using System;
using System.ComponentModel;

using xonline.common.installer;
using xonline.common.mgmt;

namespace xonline.xuser.service
{
    [RunInstaller(true)]
    public class Installer : XomConfiguratorInstall
    {
    }

    [RunInstaller(true)]
    public class PerformanceCounterInstaller : XomPerformanceCounterInstall
    {
    }
}