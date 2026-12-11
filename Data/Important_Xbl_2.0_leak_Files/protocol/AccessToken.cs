using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using xonline.common.service;

using xonline.common.mgmt;
using xonline.common.config;

[assembly: XomAreaDefinition(XomAreaName.atTrace)]

namespace xonline.common.protocol 
{

    public class AccessToken
    {
        public ushort _operation;
        public ushort _version = accessTokenVersion;
        public uint   _serviceId;
        public uint   _flags;
        public ulong  _userPuid;
        public ulong  _xboxPuid;
        public ushort _pathNameSize;
        public string _pathName;
        public ushort _signatureSize;
        public byte[] _signature;
        
        // Alternative SignOnBehalf URL
        protected string _altSignUrl = null;
    
        public const ushort baseTokenSize = 32;
        public const ushort accessTokenVersion = 1;

        string _verifyUrl
        {
            get
            {
                IVirtualInterfaceInfo info = Config.GetVirtualInterface(VirtualInterface.xsig_int, Config.SiteId);
                return info.Protocol + "://" + info.IPAddressString + ':' + info.Port + '/' + info.VDir + "/VerifySignature.ashx";
            }
        }

        string _signUrl
        {
            get
            {
                if(_altSignUrl == null)
                {
                    IVirtualInterfaceInfo info = Config.GetVirtualInterface(VirtualInterface.xsig_int, Config.SiteId);
                    return info.Protocol + "://" + info.IPAddressString + ':' + info.Port + '/' + info.VDir + "/SignOnBehalf.ashx";
                }
                else
                {
                    return _altSignUrl;
                }
            }
        }

        int _xsigTimeout
        {
            get
            {
                IVirtualInterfaceInfo info = Config.GetVirtualInterface(VirtualInterface.xsig_int, Config.SiteId);
                return info.Timeout;
            }
        }

        public virtual void ReadFrom(BinaryReader r)
        {
            // read common data
            _operation    = r.ReadUInt16();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: operation="+_operation.ToString("d"));
            _version      = r.ReadUInt16();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: version="+_version.ToString("d"));
            _serviceId    = r.ReadUInt32();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: serviceId="+_serviceId.ToString("X"));
            _flags        = r.ReadUInt32();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: flags="+_flags.ToString("X"));
            _userPuid     = r.ReadUInt64();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: userPuid="+_userPuid.ToString("X"));
            _xboxPuid     = r.ReadUInt64();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: xboxPuid="+_xboxPuid.ToString("X"));
            _pathNameSize = r.ReadUInt16();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: pathNameSize="+_pathNameSize.ToString("d"));
            if ( _pathNameSize > 0 )
            {
                _pathName = Encoding.UTF8.GetString(r.ReadBytes(_pathNameSize));
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: pathName="+_pathName);
            }

            // read data specific to request token
            ReadFromInternal(r);

            // read signature data if present
            _signatureSize = r.ReadUInt16();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "AccessToken: ReadFrom: signatureSize="+_signatureSize.ToString("d"));
            if ( _signatureSize > 0 )
            {
                _signature = r.ReadBytes(_signatureSize);
            }
        }
        
        public virtual void WriteTo(BinaryWriter w)
        {
            // write everything but the signature
            WriteToSign(w);
            
            // write the signature
            _signatureSize = (ushort) ((_signature == null ? 0 : ProtocolConstants.sizeSignature));

            w.Write(_signatureSize);
            if ( _signatureSize > 0 )
            {
                w.Write(_signature);
            }
        }
        
        // WriteToSign
        // Write all data excluding signature field.  Used to create byte array
        // to sign or validate using signature server.
        public virtual void WriteToSign(BinaryWriter w)
        {
            byte[] encodedName = null;
            
            _pathNameSize = 0;
            if ( _pathName != null )
            {
                encodedName = Encoding.UTF8.GetBytes(_pathName);
                _pathNameSize = (ushort) encodedName.Length;
            }
            
            w.Write(_operation);
            w.Write(_version);
            w.Write(_serviceId);
            w.Write(_flags);
            w.Write(_userPuid);
            w.Write(_xboxPuid);
            w.Write(_pathNameSize);
            if ( _pathNameSize > 0 )
            {
                w.Write(encodedName);
            }

            // write data specific to request token
            WriteToInternal(w);
        }
    
        protected virtual void ReadFromInternal(BinaryReader r)
        {
        }
        
        protected virtual void WriteToInternal(BinaryWriter w)
        {
        }

        protected virtual ushort SizeInternal()
        {
            return 0;
        }
        
        // Size
        // Return the size of the AccessToken in bytes
        public virtual ushort Size()
        {
            return (ushort) (baseTokenSize + _pathNameSize + _signatureSize + SizeInternal());
        }

        public virtual void Validate()
        {
            if ( _version != AccessToken.accessTokenVersion )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid version: " + _version);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_147, 
                    "Validate: invalid version: " + _version);
            }
            if ( _pathNameSize == 0 || _pathNameSize > ProtocolConstants.maxSizeName )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid pathNameSize: " + _pathNameSize);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_148, 
                    "Validate: invalid pathNameSize: " + _pathNameSize);
            }
            if ( _pathNameSize != _pathName.Length )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_149, 
                    "Validate: pathNameSize mismatch.");
            }
            if ( _signatureSize != 0 && _signatureSize != ProtocolConstants.sizeSignature )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid signature size: " + _signatureSize);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_150, 
                    "Validate: invalid signature size: " + _signatureSize);
            }
            
            // This check needs to be removed if we ever make use of the
            // flags field in the protocol.
            if ( _flags != 0 && _flags != 1 )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid flags: " + _flags);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_151, 
                    "Validate: invalid flags: " + _flags);
            }
        }

        // this version of SignOnBehalf will take the authData from SGInfo
        public virtual void SignOnBehalf(XOService serviceId)
        {
            SGInfo sgInfo = SGInfo.Current;
            
            XSigAuthData authData = new XSigAuthData();
            authData._titleID = sgInfo.TitleId;
            authData._titleVersion = sgInfo.TitleVersion;
            authData._userID1 = sgInfo.LogonUsers[0].qwUserID;
            authData._userID2 = sgInfo.LogonUsers[1].qwUserID;
            authData._userID3 = sgInfo.LogonUsers[2].qwUserID;
            authData._userID4 = sgInfo.LogonUsers[3].qwUserID;
            authData._XboxID = sgInfo.MachineId;
            
            SignOnBehalf(serviceId, authData);
        }

        public virtual void SignOnBehalf(XOService serviceId, XSigAuthData authData)
        {
            XSigSignOnBehalfRequest signRequest = new XSigSignOnBehalfRequest();
            signRequest._serviceId = (uint) serviceId;
            signRequest._authData = authData;            
            
            MemoryStream m = new MemoryStream();
            BinaryWriter w = new BinaryWriter(m);
            WriteToSign(w);
            byte[] b = m.ToArray();
            SHA1 sha1 = new SHA1CryptoServiceProvider();
            signRequest._digest = sha1.ComputeHash(b);

            // Make a single byte array with all of the required data needed
            // for the signature server request.  Making just 1 Write call
            // to send the request data instead of 3 separate Write calls for
            // the individual components makes the thread less likely to get
            // interrupted in midstream and thus less susceptable to timeouts.
            byte[] requestData = (byte[]) signRequest;
            
            HResult hr = HResult.S_OK;
            
            try
            {
                WebRequest req = WebRequest.Create( _signUrl);
                req.Timeout = _xsigTimeout;
                req.Method = "POST";
                req.ContentType = "xon/" + ((int)XOService.Signature_Server).ToString("x");
                req.ContentLength = requestData.Length;
                
                Stream reqStream = req.GetRequestStream();
                w = new BinaryWriter(reqStream);
                w.Write(requestData);
                reqStream.Close();

                WebResponse resp = req.GetResponse();
                Stream respStream = resp.GetResponseStream();
                BinaryReader r = new BinaryReader(respStream);
                hr = r.ReadUInt32();
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "SignOnBehalf: hr = " + hr);
                _signature = r.ReadBytes(ProtocolConstants.sizeSignature); //TODO: fix this
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "SignOnBehalf: XSig returned signature: " + ByteConvert.ToString(_signature));
            }
            catch (Exception e)
            {
                if ( e is WebException )
                {
                    WebException we = ((WebException) e);
                    string xerr = "";
                    string responseText = "";
                    
                    if ( we.Response != null )
                    {
                        StreamReader sr = new StreamReader(we.Response.GetResponseStream());
                        responseText = sr.ReadToEnd();
                        
                        if ( we.Response.Headers != null )
                        {
                            xerr = we.Response.Headers["X-Err"];
                        }
                    }
                    
                    Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "SignOnBehalf: caught exception: " + we + ", response: " + responseText);

                    if ( xerr != null && xerr != "" )
                    {
                        Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "SignOnBehalf: X-Err: " + xerr);
                        hr = HResult.Parse(xerr);
                    }
                    else
                    {
                        Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "SignOnBehalf: No X-Err header found.");
                        hr = HResult.XONLINE_E_ACCESS_TOKEN_ERROR;
                    }
                }
                else
                {
                    Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "SignOnBehalf: caught exception: " + e);
                    hr = HResult.XONLINE_E_ACCESS_TOKEN_ERROR;
                }
            }
            
            if ( HResult.Failed(hr) )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "SignOnBehalf: failed with hr = " + hr);
                throw new XRLException(hr, XEvent.Id.COMMON_CODE_152, "SignOnBehalf: failed with hr = " + hr);
            }
        }

        public virtual uint SigningService
        {
            get
            {
                uint serviceId = BitConverter.ToUInt32(_signature, 4);
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "SigningService.get: signed on behalf of service: " + serviceId.ToString("x"));
                return serviceId;
            }
        }
    
        public virtual void VerifySignature()
        {
            VerifySignature((XOService)Int32.MinValue);
        }

        public virtual void VerifySignature(XOService serviceId)
        {
            MemoryStream m = new MemoryStream();
            BinaryWriter w = new BinaryWriter(m);
            WriteToSign(w);
            byte[] b = m.ToArray();
            SHA1 sha1 = new SHA1CryptoServiceProvider();
            byte[] digest = sha1.ComputeHash(b);
            
            HResult hr = HResult.E_FAIL;
            int expectedServiceId = (int) serviceId;
            
            try
            {
                // If serviceId == Int32.MinValue, then we don't care about
                // what service created the signature.
                if ( expectedServiceId != Int32.MinValue )
                {
                    // the service id that created the signature is stored as
                    // bytes 5-8 of the signature blob
                    uint actualServiceId = BitConverter.ToUInt32(_signature, 4);
                    Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, String.Format("VerifySignature: expected service id: {0}, actual service id: {1}", expectedServiceId, actualServiceId));

                    // Check the service id that was included in the
                    // signature.
                    if ( actualServiceId != expectedServiceId )
                    {
                        throw new
                            XRLException(HResult.XONLINE_E_STORAGE_INVALID_ACCESS_TOKEN, XEvent.Id.COMMON_CODE_153,
                                String.Format("VerifySignature: expected service id: {0}, found service id: {1}", expectedServiceId, actualServiceId));
                    }

                    // Also check the service id that was included in the
                    // protocol request.
                    if ( _serviceId != expectedServiceId )
                    {
                        throw new
                            XRLException(HResult.XONLINE_E_STORAGE_INVALID_ACCESS_TOKEN, XEvent.Id.COMMON_CODE_154,
                                String.Format("VerifySignature: expected service id: {0}, protocol service id: {1}", expectedServiceId, _serviceId));
                    }
                }

                // Make a single byte array with all of the required data
                // needed for the signature server request.  Making just 1
                // Write call to send the request data instead of 2 separate
                // Write calls for the digest and signature makes the thread
                // less likely to get interrupted in midstream and thus less
                // susceptable to timeouts.
                byte[] requestData = new byte[digest.Length + _signature.Length];
                Array.Copy(digest, 0, requestData, 0, digest.Length);
                Array.Copy(_signature, 0, requestData, digest.Length, _signature.Length);

                WebRequest req = WebRequest.Create(_verifyUrl);
                req.Timeout = _xsigTimeout;
                req.Method = "POST";
                req.ContentType = "xon/" + ((int)XOService.Signature_Server).ToString("x");
                req.ContentLength = digest.Length + _signature.Length;
                
                Stream reqStream = req.GetRequestStream();
                w = new BinaryWriter(reqStream);
                w.Write(requestData);
                reqStream.Close();

                WebResponse resp = req.GetResponse();
                Stream respStream = resp.GetResponseStream();
                BinaryReader r = new BinaryReader(respStream);
                hr = r.ReadUInt32();
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "VerifySignature: hr = " + hr);
            }
            catch (Exception e)
            {
                if ( e is WebException )
                {
                    WebException we = ((WebException) e);
                    string xerr = "";
                    string responseText = "";

                    if ( we.Response != null )
                    {
                        StreamReader sr = new StreamReader(we.Response.GetResponseStream());
                        responseText = sr.ReadToEnd();

                        if ( we.Response.Headers != null )
                        {
                            xerr = we.Response.Headers["X-Err"];
                        }
                    }
                    
                    Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "VerifySignature: caught exception: " + we + ", response: " + responseText);
                    
                    if ( xerr != null && xerr != "" )
                    {
                        Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "VerifySignature: X-Err: " + xerr);
                        hr = HResult.Parse(xerr);

                        // We will log a security error event that contains the
                        // specific xerr from the signature server and all of
                        // the SGInfo associated with the request.
                        Xom.NtEvent(XEvent.Id.COMMON_HACK_7, we,
                            "AccessToken.VerifySignature: signature server returned hr = " + xerr
                        );
                    }
                    else
                    {
                        Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "VerifySignature: No X-Err header found.");

                        if (we.Status == WebExceptionStatus.Timeout)
                        {
                            Xom.NtEvent(XEvent.Id.COMMON_COMM_12, we, 
                               "AccessToken.VerifySignature: signature server timeout error; current timeout is " + _xsigTimeout + " ms.  " +
                               "Verify that the signature server is running and there is connectivity to STFD."
                            );
                        }
                        else
                        {
                            Xom.NtEvent(XEvent.Id.COMMON_COMM_13, we, 
                                "AccessToken.VerifySignature: failed to receive response from signature server."
                            );
                        }
                        hr = HResult.XONLINE_E_ACCESS_TOKEN_ERROR;
                    }
                }
                else
                {
                    Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "VerifySignature: caught exception: " + e);
                    hr = HResult.XONLINE_E_ACCESS_TOKEN_ERROR;
                }
            }
            
            if ( HResult.Failed(hr) )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "VerifySignature: failed with hr = " + hr);
                throw new XRLException(hr, XEvent.Id.COMMON_CODE_155, "VerifySignature: failed");
            }
        }
    
        public override string ToString()
        {
            return
                " _operation:"+((ushort)_operation)+
                " _version:"+_version+
                " _serviceId:0x"+_serviceId.ToString("X")+
                " _flags:"+_flags+
                " _userPuid:0x"+_userPuid.ToString("X")+
                " _xboxPuid:0x"+_xboxPuid.ToString("X")+
                " _pathNameSize:"+_pathNameSize+
                " _pathName:"+_pathName+
                " _signatureSize:"+_signatureSize+
                " _signature:"+(_signature!=null ? "(binary)" : "null");
        }
        
        public void SetAltSignUrl(
            string altSignUrl
        )
        {
            _altSignUrl = altSignUrl;
        }
    }

    public class ReadFileToken : AccessToken
    {
        public long _tokenExpirationDate;

        public ReadFileToken()
        {
        }
        
        public ReadFileToken(BinaryReader r)
        {
            this.ReadFrom(r);
        }
        
        protected override void ReadFromInternal(BinaryReader r)
        {
            _tokenExpirationDate = r.ReadInt64();
        }

        protected override void WriteToInternal(BinaryWriter w)
        {
            w.Write(_tokenExpirationDate);
        }

        protected override ushort SizeInternal()
        {
            return 8;
        }
        public override void Validate()
        {
            base.Validate();

            // TODO: there should be base class that ReadFileToken and EnumerateFilesToken derive from.  For now, let enumerate use ReadFileToken class
            if ( _operation != (ushort) Operation.FileRead && _operation != (ushort) Operation.FileEnumerate &&
                 _operation != (ushort) Operation.ReadTitleFiles)
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid operation: " + _operation);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_156, 
                    "Validate: invalid operation: " + _operation);
            }

            if ( _tokenExpirationDate != 0 && _tokenExpirationDate < DateTime.Now.ToFileTime() )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_157,
                    "Validate: tokenExpirationDate is in the past: " + _tokenExpirationDate);
            }
        }
    }

    public class WriteFileToken : AccessToken
    {
        public long _tokenExpirationDate;
        public long _fileExpirationDate;
        public uint _maxFileSize;

        public WriteFileToken()
        {
        }
        
        public WriteFileToken(BinaryReader r)
        {
            this.ReadFrom(r);
        }
        
        protected override void ReadFromInternal(BinaryReader r)
        {
            _tokenExpirationDate = r.ReadInt64();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "WriteFileToken: ReadFrom: tokenExpirationDate="+_tokenExpirationDate.ToString());
            _fileExpirationDate = r.ReadInt64();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "WriteFileToken: ReadFrom: fileExpirationDate="+_fileExpirationDate.ToString());
            _maxFileSize = r.ReadUInt32();
            Xom.Trace(XomAreaName.atTrace, LogLevel.L_LOW, "WriteFileToken: ReadFrom: maxFileSize="+_maxFileSize.ToString());
        }

        protected override void WriteToInternal(BinaryWriter w)
        {
            w.Write(_tokenExpirationDate);
            w.Write(_fileExpirationDate);
            w.Write(_maxFileSize);
        }

        protected override ushort SizeInternal()
        {
            return 20;
        }

        public override void Validate()
        {
            base.Validate();
            
            if ( _operation != (ushort) Operation.FileWrite )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid operation: " + _operation);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_158, 
                    "Validate: invalid operation: " + _operation);
            }

            // DateTime.Now gives us localtime; calling ToFileTime() adds
            // UTC offset giving us a result that is the current time in UTC
            long now = DateTime.Now.ToFileTime();
            
            if ( _fileExpirationDate != 0 && _fileExpirationDate < now )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: fileExpirationDate is in the past.");
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_159,
                    "Validate: fileExpirationDate is in the past: " + _fileExpirationDate);
            }
            if ( _tokenExpirationDate != 0 && _tokenExpirationDate < now )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_160,
                    "Validate: tokenExpirationDate is in the past: " + _tokenExpirationDate);
            }
        }

        public override string ToString()
        {
            string baseString = base.ToString();
            return baseString +
                " _fileExpirationDate:" + 
                " _maxFileSize:"+_maxFileSize;
        }
    }
    
    public class RemoveFileToken : AccessToken
    {
        public long _tokenExpirationDate;

        public RemoveFileToken()
        {
        }
        
        public RemoveFileToken(BinaryReader r)
        {
            this.ReadFrom(r);
        }
        
        protected override void ReadFromInternal(BinaryReader r)
        {
            _tokenExpirationDate = r.ReadInt64();
        }

        protected override void WriteToInternal(BinaryWriter w)
        {
            w.Write(_tokenExpirationDate);
        }

        protected override ushort SizeInternal()
        {
            return 8;
        }
    
        public override void Validate()
        {
            base.Validate();
            
            if ( _operation != (ushort) Operation.FileRemove )
            {
                Xom.Trace(XomAreaName.atTrace, LogLevel.L_ERROR, "Validate: invalid operation: " + _operation);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_161, 
                    "Validate: invalid operation: " + _operation);
            }
            if ( _tokenExpirationDate != 0 && _tokenExpirationDate < DateTime.Now.ToFileTime() )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_162,
                    "Validate: tokenExpirationDate is in the past: " + _tokenExpirationDate);
            }
        }
    }
}
