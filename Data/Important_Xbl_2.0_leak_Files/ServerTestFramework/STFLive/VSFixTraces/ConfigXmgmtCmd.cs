using System;
using System.Runtime.InteropServices;
using STF.common.mgmt;
using STF.common.service;
using STF.common.utilities2;

namespace STF.common.config
{

[ComVisible(false)]
public class ConfigXmgmtCmd
{
    private XomAdminSession _xomAdminSession = null;
    private int _timeout = 0;

    public static void Init()
    {
        XomControl.ControlRequestEvent += ConfigXmgmtCmd.OnControlRequest;
    }

    private static void OnControlRequest(object sender, ControlRequestEventArgs args)
    {
        try
        {
            switch (args.Command)
            {
                case "help":
                    XomControlConnection.SendMessage(
                        "Config help:\r\n" +
                        " configcache -- display the state of the config cache \r\n" +
                        " configcacheflush -- drops all cached configuration from memory\r\n" +
                        " configcacherefresh -- forces the config class to look for\r\n" +
                        "                       config updates in NPDB immediately\r\n" +
                        " ForceGC -- force an immediate garbage collection \r\n" +
                        "\r\n",
                        args.RequestId);
                    args.Handled = true;
                    break;

                case "configcache":
                    {
                        string cacheCommand = (args.CommandArgs.Length != 0) ? args.CommandArgs[0] : string.Empty;
                        XomControlConnection.SendMessage(Config.DefaultInstance.ProcessConfigCache(cacheCommand, args.CommandArgs), args.RequestId);
                        args.Handled = true;
                    }  break;

                case "configcacherefresh":
                    XomControlConnection.SendMessage(Config.DefaultInstance.ProcessConfigCacheRefresh(), args.RequestId);
                    args.Handled = true;
                    break;

                case "configcacheflush":
                    Config.DefaultInstance.DiscardCachedValues();
                    XomControlConnection.SendMessage("Cache flush successful.", args.RequestId);
                    args.Handled = true;
                    break;

                case "forcegc":
                    long bytes = GC.GetTotalMemory(true);
                    XomControlConnection.SendMessage("Collection complete. Bytes currently allocated: " + bytes + "\r\n", args.RequestId);
                    args.Handled = true;
                    break;
            }
        }
        catch (Exception e)
        {
            XomControlConnection.SendMessage("Error: " + e + "\r\n\r\n", args.RequestId);
            Xom.NtEvent(XEvent.Id.COMMON_INFO_8, Config.ComponentName + "\n" + "In Config.OnControlRequest\n" + "args.FullCommand: " + args.FullCommand + "\n" + "args.Command: " + args.Command + "\n" + "args.CommandArgs: " + CollectionUtil.ToString(args.CommandArgs) + "\n" + "args.RequestId: " + args.RequestId + "\n");
        }
    }

    public ConfigXmgmtCmd(XomAdminSession xomAdminSession, int timeout)
    {
        _xomAdminSession = xomAdminSession;
        _timeout = timeout;
    }

    public void Close()
    {
        _xomAdminSession.Close();
        _xomAdminSession = null;
    }

    private void CheckAdminSessionOpen()
    {
        if (_xomAdminSession == null)
        {
            throw new Exception("Xmgmt admin session has been closed");
        }
    }

    private string SimpleCommand(
        string process,
        string component,
        string command)
    {
        CheckAdminSessionOpen();

        string[] responses;
        int resultCode;
        _xomAdminSession.SendCommand(
            process,
            component,
            command,
            _timeout,
            out responses,
            out resultCode);

        if (responses.Length != 1)
        {
            throw new Exception(command+" command had "
                + (responses.Length - 1)
                + " responses; 1 response was expected");
        }

        return responses[0];
    }

    public bool ConfigCacheFlush(
        string process,
        string component)
    {
        string response = SimpleCommand(process, component, "configcacheflush");
        return response.Contains("successful");
    }

    public bool ConfigCacheRefresh(
        string process,
        string component)
    {
        string response = SimpleCommand(process, component, "configcacherefresh");
        if (response.StartsWith("No"))
        {
            return false;
        }
        return true;
    }

    private string ConfigCache(
        string process,
        string component,
        string subcommand)
    {
        return SimpleCommand(process, component, "configcache "+subcommand);
    }

    private string ConfigCache(
        string process,
        string component,
        string subcommand,
        string param1)
    {
        return SimpleCommand(process, component, "configcache "+subcommand+" "+param1);
    }

    private string ConfigCache(
        string process,
        string component,
        string subcommand,
        string param1,
        string param2)
    {
        return SimpleCommand(process, component, "configcache "+subcommand+" "+param1+" "+param2);
    }

    public string AssemblyPath(string process, string component)
    {
        return ConfigCache(process, component, "assemblypath");
    }

    public string CacheRefreshInterval(string process, string component)
    {
        return ConfigCache(process, component, "cacherefreshinterval");
    }

    public string Component(string process, string component)
    {
        return ConfigCache(process, component, "component");
    }

    public string ComponentName(string process, string component)
    {
        return ConfigCache(process, component, "componentname");
    }

    public string Environment(string process, string component)
    {
        return ConfigCache(process, component, "environment");
    }

    public string Interface(string process, string component, string name, string server)
    {
        return ConfigCache(process, component, "interface", name, server);
    }

    public string Interfaces(string process, string component)
    {
        return ConfigCache(process, component, "interfaces");
    }

    public string InterfaceBucket(string process, string component, string name)
    {
        return ConfigCache(process, component, "interfacebucket", name);
    }

    public string InterfaceBuckets(string process, string component)
    {
        return ConfigCache(process, component, "interfacebuckets");
    }

    public string LatestChangeId(string process, string component)
    {
        return ConfigCache(process, component, "latestchangeid");
    }

    public string MainSiteId(string process, string component)
    {
        return ConfigCache(process, component, "mainsiteid");
    }

    public string MinEventInterval(string process, string component)
    {
        return ConfigCache(process, component, "mineventinterval");
    }

    public string MultiSetting(string process, string component, string name)
    {
        return ConfigCache(process, component, "multisetting", name);
    }

    public string MultiSettings(string process, string component)
    {
        return ConfigCache(process, component, "multisettings");
    }

    public string NpdbConnectionString(string process, string component)
    {
        return ConfigCache(process, component, "npdbconnectionstring");
    }

    public string NpdbDatabase(string process, string component)
    {
        return ConfigCache(process, component, "npdbdatabase");
    }

    public string NpdbServer(string process, string component)
    {
        return ConfigCache(process, component, "npdbserver");
    }

    public string Server(string process, string component)
    {
        return ConfigCache(process, component, "server");
    }

    public string ServerList(string process, string component, string name)
    {
        return ConfigCache(process, component, "serverlist", name);
    }

    public string ServerLists(string process, string component)
    {
        return ConfigCache(process, component, "serverlists");
    }

    public string Setting(string process, string component, string name)
    {
        return ConfigCache(process, component, "setting", name);
    }

    public string Settings(string process, string component)
    {
        return ConfigCache(process, component, "settings");
    }

    public string SiteId(string process, string component)
    {
        return ConfigCache(process, component, "siteid");
    }

    public string VirtualInterface(string process, string component, string name, int siteId)
    {
        return ConfigCache(process, component, "virtualinterface", name, siteId.ToString());
    }

    public string VirtualInterfaces(string process, string component)
    {
        return ConfigCache(process, component, "virtualinterfaces");
    }

    public string VirtualInterfaceList(string process, string component, int siteId)
    {
        return ConfigCache(process, component, "virtualinterfacelist", siteId.ToString());
    }

    public string VirtualInterfaceLists(string process, string component)
    {
        return ConfigCache(process, component, "virtualinterfacelists");
    }

}

}
