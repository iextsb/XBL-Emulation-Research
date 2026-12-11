using System;
using System.Xml;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using System.Collections;
using System.DirectoryServices;
using System.Reflection;

namespace xonline.common.installer 
{

    class MachineConfigEditor
    {
        private XmlDocument _doc            = null;
        private XmlNode     _sysdiag        = null;
        private XmlNode     _sysweb         = null;
        private XmlNode     _sysnet         = null;
        private XmlNode     _sysnetSettings = null;
        private string      _path           = null;


        public XmlDocument Doc
        {
            get
            {
                if (_doc == null)
                {
                    _doc = new XmlDocument();
                    _doc.Load(Path);
                }
                return _doc;
            }
        }
            

        public string Path
        {
            get
            {
                if (_path == null)
                {
                    // $REVIEW (michion): Need to remove this hardcoded version/path for something better...
                    _path = Environment.GetEnvironmentVariable("systemroot") + "\\microsoft.net\\framework\\v2.0.50727\\config\\machine.config";

                    if (!File.Exists(_path))
                        throw new ApplicationException("Unable to local configuration file: " + _path);
                }
                return _path;
            }
        }
            

        public XmlNode SysDiag
        {
            get
            {
                if (_sysdiag == null)
                {
                    _sysdiag = Doc.DocumentElement.SelectSingleNode("system.diagnostics");
    
                    if (_sysdiag == null)
                    {
                        _sysdiag = Doc.CreateNode(XmlNodeType.Element, "system.diagnostics", "");
                        Doc.DocumentElement.AppendChild(_sysdiag);
                    }
                }
                return _sysdiag;
            }
        }
            

        public XmlNode SysWeb
        {
            get
            {
                if (_sysweb == null)
                {
                    _sysweb = Doc.DocumentElement.SelectSingleNode("system.web");
    
                    if (_sysweb == null)
                    {
                        _sysweb = Doc.CreateNode(XmlNodeType.Element, "system.web", "");
                        Doc.DocumentElement.AppendChild(_sysweb);
                    }
                }
                return _sysweb;
            }
        }
            
        public XmlNode SysNet
        {
            get
            {
                if (_sysnet == null)
                {
                    _sysnet = Doc.DocumentElement.SelectSingleNode("system.net");
    
                    if (_sysnet == null)
                    {
                        _sysnet = Doc.CreateNode(XmlNodeType.Element, "system.net", "");
                        Doc.DocumentElement.AppendChild(_sysnet);
                    }
                }
                return _sysnet;
            }
        }

        public XmlNode SysNetSettings
        {
            get
            {
                if (_sysnetSettings == null)
                {
                
                    _sysnetSettings = SysNet.SelectSingleNode("settings");
                    
                    if (_sysnetSettings == null)
                    {
                        _sysnetSettings = Doc.CreateNode(XmlNodeType.Element, "settings", "");
                        SysNet.AppendChild(_sysnetSettings);
                    }
                }
                
                return _sysnetSettings;
            }
        }


        public void ClearVersionHeader()
        {
            XmlNode http = SysWeb.SelectSingleNode("httpRuntime");
            if (http == null)
            {

                http = Doc.CreateNode(XmlNodeType.Element, "httpRuntime", null);
                SysWeb.AppendChild(http);
            }

            if (http.Attributes["enableVersionHeader"] == null)
            {
                XmlNode attr = Doc.CreateNode(XmlNodeType.Attribute, "enableVersionHeader", null);
                attr.Value = "false";
                http.Attributes.SetNamedItem(attr);
            }
            else
            {
                http.Attributes["enableVersionHeader"].Value = "false";
            }
        }


    
        public void SetPerfCtrFileMapSize()
        {
            SetPerfCtrFileMapSize(5242880);
        }


        public void SetPerfCtrFileMapSize(uint size)
        {
            XmlNode perf = SysDiag.SelectSingleNode("performanceCounters");
            if (perf == null)
            {
                perf = Doc.CreateNode(XmlNodeType.Element, "performanceCounters", null);
                SysDiag.AppendChild(perf);
            }

            IncreaseAttribute(perf, "filemappingsize", size);
        }


        
    
    
        public void SetProcessModel()
        {
            SetProcessModel(60,100,100);
        }


        public void SetProcessModel(uint cMemory, uint ctWork, uint ctIO)
        {
            XmlNode proc = SysWeb.SelectSingleNode("processModel");
            if (proc == null)
            {
                proc = Doc.CreateNode(XmlNodeType.Element, "processModel", null);
                SysDiag.AppendChild(proc);
            }

            IncreaseAttribute(proc, "memoryLimit", cMemory);
            IncreaseAttribute(proc, "maxWorkerThreads", ctWork);
            IncreaseAttribute(proc, "maxIoThreads", ctIO);
        }

        /*
            <settings>
                <servicePointManager expect100Continue="false"/>
            </settings>
        */
        public void SetHttpContinue(bool bSet)
        {
            XmlNode node = SysNetSettings.SelectSingleNode("servicePointManager");
            if (node == null)
            {
                node = Doc.CreateNode(XmlNodeType.Element, "servicePointManager", null);
                SysNetSettings.AppendChild(node);
            }

            SetAttribute(node, "expect100Continue", bSet.ToString());
        }
    
        private void SetAttribute(XmlNode node, string attrName, string attrValue)
        {
            if (node.Attributes[attrName] == null)
            {
                XmlNode attr = Doc.CreateNode(XmlNodeType.Attribute, attrName, null);
                attr.Value = attrValue.ToString();
                node.Attributes.SetNamedItem(attr);
            }
            else
            {
                node.Attributes[attrName].Value = attrValue;
            }
        }
        
        private void IncreaseAttribute(XmlNode node, string attrName, uint attrValue)
        {
            if (node.Attributes[attrName] == null)
            {
                XmlNode attr = Doc.CreateNode(XmlNodeType.Attribute, attrName, null);
                attr.Value = attrValue.ToString();
                node.Attributes.SetNamedItem(attr);
            }
            else
            {
                uint currSize = Convert.ToUInt32(node.Attributes[attrName].Value);

                if (attrValue > currSize)
                    node.Attributes[attrName].Value = attrValue.ToString();
            }
        }
        
    
    
    
        public void Commit()
        {
            int     retriesLeft = 10;
            bool    complete   = false;

            while (retriesLeft>0 && !complete)
            {
                try
                {
                    Doc.Save(Path);
                    complete = true;
                }
                catch (System.IO.IOException)
                {
                    retriesLeft--;
                    Thread.Sleep(3000);     // based on empirical data from XeTestNet, 3 second seems to 
                                            // be around the amount of time needed to avoid a second retry
                }
            }

            if (!complete)
            {
                throw new Exception("ERROR: Unable to write changes to machine.config after 10 retries");
            }
        }
    }



/*
    class test
    {
        [STAThread]
        static void Main(string[] args)
        {
            MachineConfigEditor foo = new MachineConfigEditor();

            foo.SetPerfCtrFileMapSize(88908803);
            foo.ClearVersionHeader();
            foo.SetProcessModel(88, 88, 888);
            foo.Commit();
        }
    
    }
*/


} //namespace
