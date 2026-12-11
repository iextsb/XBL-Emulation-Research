using System;
using System.IO;
using System.Xml;

namespace ServerTestFramework.Utilities
{
    public class XmlFileReportDestination : InfiniteLifetimeMarshalByRefObject, Report.Destination
    {
        private readonly string _filename;
        private XmlWriter _writer;
        private FileStream _stream;
        private bool _finished;

        public string Filename
        {
            get { return _filename; }
        }

        private void Initialize()
        {
            string path = Path.GetDirectoryName(Filename);

            if (path.Length > 0 && !Directory.Exists(path))
                Directory.CreateDirectory(path);

            XmlWriterSettings settings = new XmlWriterSettings();
            settings.CheckCharacters = false;
            settings.ConformanceLevel = ConformanceLevel.Fragment;
            settings.OmitXmlDeclaration = true;

            _stream = new FileStream(Filename, FileMode.Create);
            _writer = XmlWriter.Create(_stream, settings);
            _writer.WriteStartElement("Report");
            _writer.WriteRaw("\r\n");
            _finished = false;

            string testName;
            ThreadTracker.GetTest(out testName);
            Log(Report.INFO, "", Filename + ": stream opened for logging", testName, System.DateTime.Now);
        }

        public XmlFileReportDestination(string filename)
        {
            _filename = filename;
            Initialize();
        }

        public XmlFileReportDestination(string path, string filename, DateTime dt)
        {
            _filename = String.Format(
                path + "\\{0}-{1}-{2}-{3}-{4}-{5}-{6}.txt",
                filename,
                dt.Year,
                dt.Month,
                dt.Day,
                dt.Hour,
                dt.Minute,
                dt.Second
                );
            Initialize();
        }

        ~XmlFileReportDestination()
        {
            Close();
        }

        // Implemented from Report.Destination
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            lock (this)
            {
                if (!_finished && _writer != null && _writer.WriteState != WriteState.Closed)
                {
                    _writer.WriteStartElement("LogEntry");
                    _writer.WriteAttributeString("Date", date.ToString());
                    _writer.WriteAttributeString("Path", path);
                    _writer.WriteAttributeString("Test", testName);
                    _writer.WriteCData(message);
                    _writer.WriteEndElement();
                    _writer.WriteRaw("\r\n");
                    _writer.Flush();
                }
            }
        }

        public void FinishXml()
        {
            lock (this)
            {
                if (!_finished)
                {
                    _finished = true;
                    _writer.WriteEndElement();
                }
            }
        }

        public void Close()
        {
            lock (this)
            {
                if (_writer != null && _writer.WriteState != WriteState.Closed)
                {
                    if (!_finished)
                        FinishXml();

                    _writer.Close();
                    _writer = null;
                }

                if (_stream != null)
                {
                    _stream.Close();
                    _stream.Dispose();
                    _stream = null;
                }
            }
        }
    }
}
