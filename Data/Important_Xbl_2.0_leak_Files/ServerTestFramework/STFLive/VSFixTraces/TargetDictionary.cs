using System.Runtime.InteropServices;

using STF.common.config;

namespace STF.common.mgmt
{
[ComVisible(false)]
public class TargetDictionary : XomDictionary<XomLogTarget>
{
    public TargetDictionary() : base()
    {
    }

    private XomLogTarget Add(string key, string[,] parameters, uint requestnum)
    {
        XomLogTarget target = null;
        string type = null;
        bool persist = true;

        //
        // find the target type
        //
        for (int n = 0; n < parameters.GetLength(0); n++)
        {
            if (parameters[n,0] == "type")
            {
                type = parameters[n,1];
            }
            else if (parameters[n, 0] == "persist")
            {
                string val = parameters[n, 1].ToLower();
                persist = val == "true" || val == "on" || val == "1";
            }
        }

        if (type == null)
        {
            // TODO: log event
            return null;
        }

        type = type.ToLower();

        //
        // create a log of the appropriate type
        //
        switch (type)
        {
        case "debugoutput":
            target = new XomDebugOutputTarget(null);
            break;

        case "console":
            target = new XomConsoleTarget(null);
            break;

        case "ntlog":
            target = new XomNtLogTarget(parameters);
            break;

        case "remote":
            target = new XomRemoteTarget(parameters);
            break;

        case "file":
            target = new XomFileTarget(parameters);
            break;

        case "report":
            target = new XomReportTarget(parameters);
            break;

        default:
            // TODO: log event
            break;
        }

        if (target != null)
        {
            target.Name = key;
            target.Session = persist ? 0 : requestnum;
            target.Params = ConfigUtil.GetParams(parameters);
            this[key] = target;
        }
        return target;
    }

    public XomLogTarget Add(string key, string settings)
    {
        string[,] parameters = ConfigUtil.GetParams(settings);

        return Add(key, parameters, 0 );
    }

    public XomLogTarget Add(string key, string settings, string defaultSettings)
    {

        string[,] parameters = ConfigUtil.GetParams(settings, defaultSettings);

        return Add(key, parameters, 0 );
    }

    public XomLogTarget Add(string key, string settings, uint requestnum)
    {
        string[,] parameters = ConfigUtil.GetParams(settings);

        return Add(key, parameters, requestnum );
    }

}
}
