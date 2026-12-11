using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.installer;

using System.ComponentModel;

[assembly: XomInstaller("aaifdreflector", typeof(xonline.common.installer.XomIisConfigurator))]

namespace PirateSGReflector
{
    [RunInstaller(true)]
    public class AAIFDReflectorInstaller: XomConfiguratorInstall
    {
    }
}
