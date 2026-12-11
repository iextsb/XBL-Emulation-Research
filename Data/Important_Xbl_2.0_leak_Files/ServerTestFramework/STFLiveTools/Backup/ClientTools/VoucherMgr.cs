using System;
using System.IO;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
	/// <summary>
	/// Utility class for running the VoucherMgr tool.
	/// </summary>
	public class VoucherMgr
	{
            private ProcessWrapper _voucherMgrProcess;
            private const string _defaultVoucherMgrPath = "D:\\webroot\\xbltools";
            static public string InvalidEMSOfferId;

            public bool IsEmsOfferId(string offerId)
            {

                try
                {
                    if (offerId == InvalidEMSOfferId) return true;
                    Guid guidId = new Guid(offerId);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            public VoucherMgr() {
                _voucherMgrProcess = new ProcessWrapper("VoucherMgr", Path.Combine(_defaultVoucherMgrPath, "VoucherMgr.exe"));
            }

            public VoucherMgr(string voucherMgrPath) : this()
            {
                _voucherMgrProcess.ExecutablePath = Path.GetFullPath(voucherMgrPath);
            }

            public string Output
            {
                get { return _voucherMgrProcess.Output; }
            }

            

            public void Import(string key_or_file, bool isFile, string emsofferid, int mediatype, string espofferid, int useCount,
                   int useSCG, uint consoleVer)
            {
                Import(key_or_file, isFile, emsofferid, mediatype, espofferid, useCount, useSCG, consoleVer, -1, -1, -1);
            }

            public void Import(string key_or_file, bool isFile, string emsofferid, int mediatype, string espofferid, int useCount,
                   int useSCG, uint consoleVer, int minseq,
                   int maxseq, int retries)
            {
                string arguments = "/import ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);
                arguments += "/emsofferid:" + emsofferid + " ";
                arguments += "/mediatype:" + mediatype + " ";
                arguments += "/espofferid:" + espofferid + " ";

                arguments += "/usecount:" + useCount + " ";
                arguments += "/SCG:" + useSCG + " ";
                arguments += "/consoleVer:" + consoleVer + " ";
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (retries != -1)
                {
                    arguments += "/retries:" + retries + " ";
                }
                if (_voucherMgrProcess.Run(arguments) != 0)
                {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
            }

            public void Import(string key_or_file, bool isFile, string offerid, int mediatype, int useCount,
                               int useSCG, uint consoleVer)
            {
                Import(key_or_file, isFile, offerid, mediatype, useCount, useSCG, consoleVer, -1, -1, -1);
            }

            public void ImportOld(string key_or_file, bool isFile, string offerid, int useCount,
                   int useSCG, uint consoleVer)
            {
                ImportOld(key_or_file, isFile, offerid, useCount, useSCG, consoleVer, -1, -1, -1);
            }

            public void Import(string key_or_file, bool isFile, string offerid, int mediatype, int useCount, 
                               int useSCG, uint consoleVer, int minseq,
                               int maxseq, int retries) {
                string arguments = "/import ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);

                if (IsEmsOfferId(offerid))
                {
                    arguments += "/emsofferid:" + offerid + " ";
                    arguments += "/mediatype:" + mediatype + " ";
                }
                else
                    arguments += "/espofferid:" + offerid + " ";

                arguments += "/usecount:" + useCount + " ";
                arguments += "/SCG:" + useSCG + " ";
                arguments += "/consoleVer:" + consoleVer + " ";
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (retries != -1) {
                    arguments += "/retries:" + retries + " ";
                }
                if (_voucherMgrProcess.Run(arguments) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
            }

            public void ImportOld(string key_or_file, bool isFile, string offerid, int useCount,
                   int useSCG, uint consoleVer, int minseq,
                   int maxseq, int retries)
            {
                string arguments = "/import ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);


                arguments += "/offerid:" + offerid + " ";

                arguments += "/usecount:" + useCount + " ";
                arguments += "/SCG:" + useSCG + " ";
                arguments += "/consoleVer:" + consoleVer + " ";
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (retries != -1)
                {
                    arguments += "/retries:" + retries + " ";
                }
                if (_voucherMgrProcess.Run(arguments) != 0)
                {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
            }            
            public void Disable(string key_or_file, bool isFile) {
                Disable(key_or_file, isFile, -1, -1);
            }

            public void Disable(string key_or_file, bool isFile, int minseq, int maxseq) {
                string arguments = "/disable ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (_voucherMgrProcess.Run(arguments) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
            }

            public void Enable(string key_or_file, bool isFile) {
                Enable(key_or_file, isFile, -1, -1);
            }

            public void Enable(string key_or_file, bool isFile, int minseq, int maxseq) {
                string arguments = "/enable ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (_voucherMgrProcess.Run(arguments) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
            }

            public void Delete(string key_or_file, bool isFile, string offerid) {
                Delete(key_or_file, isFile, offerid, -1, -1, -1);
            }


            public void Delete(string key_or_file, bool isFile, string offerid,  
                               int minseq, int maxseq, int retries) {
                string arguments = "/delete ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);
                if (offerid != "") {
                    if (IsEmsOfferId(offerid)) {
                        arguments += "/emsofferid:" + offerid + " ";
                    }
                    else
                        arguments += "/espofferid:" + offerid + " ";
                }
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (retries != -1) {
                    arguments += "/retries:" + retries + " ";
                }
                if (_voucherMgrProcess.Run(arguments) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
            }

        public void Delete(string key_or_file, bool isFile, string emsofferid, string espofferid,
               int minseq, int maxseq, int retries)
        {
            string arguments = "/delete ";
            arguments += CreateKeyOrFileArg(key_or_file, isFile);


            if (emsofferid != "")
                arguments += "/emsofferid:" + emsofferid + " ";
            
            if(espofferid !="")
                    arguments += "/espofferid:" + espofferid + " ";

           
            arguments += CreateMinMaxArg(minseq, maxseq);
            if (retries != -1)
            {
                arguments += "/retries:" + retries + " ";
            }
            if (_voucherMgrProcess.Run(arguments) != 0)
            {
                throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
            }
        }


            public string View(string key_or_file, bool isFile, int minseq, int maxseq) {
                string arguments = "/view ";
                arguments += CreateKeyOrFileArg(key_or_file, isFile);
                arguments += CreateMinMaxArg(minseq, maxseq);
                if (_voucherMgrProcess.Run(arguments) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
                return _voucherMgrProcess.Output;
            }

            public string Summary() {
                string arguments = "/summary";
                if (_voucherMgrProcess.Run(arguments) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
                return _voucherMgrProcess.Output;
            }

            public string EmsSummary()
            {
                string arguments = "/emssummary";
                if (_voucherMgrProcess.Run(arguments) != 0)
                {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
                return _voucherMgrProcess.Output;
            }

            private string CreateKeyOrFileArg(string key_or_file, bool isFile) {
                if (isFile) {
                    return "/file:" + key_or_file + " ";
                } else {
                    return "/key:" + key_or_file + " ";
                }
            }

            private string CreateMinMaxArg(int minseq, int maxseq) {
                string returnedArgs = "";
                if (minseq != -1) {
                    returnedArgs += "/minseq:" + minseq + " ";
                }
                if (maxseq != -1) {
                    returnedArgs += "/maxseq:" + maxseq + " ";
                }
                return returnedArgs;
            }

            public string ArbitraryCommand(string args) {
                if (_voucherMgrProcess.Run(args) != 0) {
                    throw new VoucherMgrException("VoucherMgr exited with error.", _voucherMgrProcess.Output);
                }
                return _voucherMgrProcess.Output;
            }


        }



	public class VoucherMgrException : ProcessException
	{
		public VoucherMgrException() : base("VoucherMgr") {}
		public VoucherMgrException(string message) : base("VoucherMgr", message) {}
		public VoucherMgrException(string message, Exception innerException) : base("VoucherMgr", message, innerException) {}
		public VoucherMgrException(string message, string output) : base("VoucherMgr", message, output) {}
		public VoucherMgrException(string message, string output, Exception innerException) :
			base("VoucherMgr", message, output, innerException) {}
	}
}
