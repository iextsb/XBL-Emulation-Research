// FrontEndCompression.cs
// Copyright (c) Microsoft Corporation

using System.Collections.Generic;
using System.Collections;
using System.Web;
using System.Text.RegularExpressions;

using STF.common.config;
using STF.common.mgmt;


namespace STF.common.feapp
{

    internal class CompressionPathList
    {
        private List<string> _paths = new List<string>();

        public void Add(string path)
        {
            if (!_paths.Contains(path))
            {
                _paths.Add(path);
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Adding '" + path + "' to compression paths");
            }
        }

        public bool ShouldCompress(string requestPath)
        {
            bool retValue = false;
            foreach (string path in _paths)
            {
                if (requestPath.StartsWith(path))
                {
                    retValue = true;
                    break;
                }
            }
            return retValue;
        }
    }

    public class FrontEndCompression
    {

        private static CompressionPathList _compressionPaths;
        private static volatile bool _fInitialized = false;
        private static object _lockInit = new object();

        static FrontEndCompression()
        {
            Config.MultiSettingChange += new MultiSettingChangeEventHandler(MultiSettingChange);
        }

        //////////////////////////////////////////////////////////
        // Initialize
        //
        // Public static methods of this class MUST call this method (Initialize) to guarantee
        // all static members are properly initialized before doing any work
        // Note: MultiSettingCHange is one exception to this rule.
        private static void Initialize()
        {
            if ( !_fInitialized )
            {
                lock ( _lockInit )
                {
                    if ( !_fInitialized )
                    {
                        string[] paths = Config.GetMultiSetting(MultiSetting.feapp_compressionPaths);
                        Load(paths);
                        
                        _fInitialized = true;
                    }
                }
            }
        }

        private static void Load(string[] paths)
        {
            CompressionPathList list = new CompressionPathList();
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Reloading compression paths");

            foreach (string path in paths) {
                list.Add(path.ToLower());                                
            }

            _compressionPaths = list;
        }


        public static void MultiSettingChange(object sender, MultiSettingChangeEventArgs eventArgs)
        {
            if (eventArgs.MultiSetting == MultiSetting.feapp_compressionPaths)
            {
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Detected configuration change for compression paths");
                Load(eventArgs.ValueNew);
            }
        }


        public static bool Compress(HttpContext context)
        {
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            // if they do not have context, or they do not have
            // a request or response,  then we cannot  compress

            if (context == null) return false;

            HttpRequest request = context.Request;
            if (request == null) return false;

            HttpResponse response = context.Response;
            if (response == null) return false;

            // we only compress configured paths stored in read
            // only CompressionPaths structure populated by feapp multi-setting

            if (!_compressionPaths.ShouldCompress(request.Path.ToLower()))
            {
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Compression not configured for path '" + request.Path + "'");
                return false;
            }

            //set the response header "Vary" to "Accept-Encoding". This will determine whether a cache is permitted to use the response to reply to a subsequent request without revalidation
            //revalidation will not happen if and only if the requests consists same "Accept-Encoding" header
            
            response.AppendHeader("Vary", "Accept-Encoding");

            // check if client accepts  compression,  and if so
            // whether they have a specific preference  to  one

            AcceptEncoding acceptEncoding = new AcceptEncoding(request);

            // right now,  we only  support  gzip  and  deflate

            bool acceptsGzip = acceptEncoding.Accepts("gzip");
            bool acceptsDeflate = acceptEncoding.Accepts("deflate");

            // if they support  both,  see  which  they  prefer
            // turn off gzip if they prefer deflated  responses

            if (acceptsGzip && acceptsDeflate) {
                acceptsGzip = acceptEncoding.Preference("gzip") >= acceptEncoding.Preference("deflate");
            }

            // then test gzip first (our preferred) which  wins
            // all the ties if they have no specific preference

            if (acceptsGzip)
            {
                response.Filter = new System.IO.Compression.GZipStream(
                    response.Filter, System.IO.Compression.CompressionMode.Compress);

                response.AppendHeader("Content-Encoding", "gzip");
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Setting gzip compression for request to '" + request.Path + "'");
            }

            // was not gzip, is not deflate, so we return false

            else if (! acceptsDeflate)
                return false;

            else {
                response.Filter = new System.IO.Compression.DeflateStream(
                    response.Filter, System.IO.Compression.CompressionMode.Compress);

                response.AppendHeader("Content-Encoding", "deflate");
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Setting deflate compression for request to '" + request.Path + "'");
            }

            // if we get here then we setup compression  filter
            // and added a content-encoding header, return true

            return true;
        }
    }


    internal class AcceptEncoding
    {
        private Dictionary<string, double> _dictionary = new Dictionary<string, double>();

        internal AcceptEncoding(HttpRequest request)
        {
            // not having the header is okay, we just won't
            // be able to give them much info when they ask

            string header = GetHeader(request);
            if (header == null) return;

            foreach (string s in header.Split(',')) {
                Parse(s);
            }
        }


        private string GetHeader(HttpRequest request)
        {
            if (request == null) return null;

            string acceptEncoding = request.Headers["Accept-Encoding"];
            if (string.IsNullOrEmpty(acceptEncoding)) return null;
            return acceptEncoding.ToLower();
        }


        private void Parse(string header)
        {
            string[] t = header.Split(';');

            if (t.Length <= 2)
            {
                string encoding = t[0].Trim();
                t = (t.Length == 1 ? "q=1.0" : t[1]).Split('=');

                if ((t.Length == 2) && (t[0].Trim() == "q"))
                {
                    double value;

                    if (double.TryParse(t[1], out value))
                    {
                        if (_dictionary.ContainsKey(encoding)) _dictionary.Remove(encoding);
                        _dictionary.Add(encoding, value);
                        return;
                    }
                }
            }

            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "AcceptEncoding : invalid header value '" + header + "'");
        }

        internal double Preference(string encoding)
        {
            double value;
            if (_dictionary.TryGetValue(encoding, out value)) return value;
            return 0.0;
        }

        internal bool Accepts(string encoding)
        {
            return Preference(encoding) > 0.0;
        }
    }
}

