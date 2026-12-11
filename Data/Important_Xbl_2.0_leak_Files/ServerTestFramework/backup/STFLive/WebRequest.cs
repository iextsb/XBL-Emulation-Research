using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;

using xonline.common.service;

using StringPair = System.Collections.Generic.KeyValuePair<string, string>;

namespace ServerTestFramework.LiveService
{
    public static class HttpMethod
    {
        public readonly static string Get = "GET";
        public readonly static string Post = "POST";

        public static String FromWebRequestType(WebRequestType type)
        {
            switch (type)
            {
                case WebRequestType.Get:
                    return HttpMethod.Get;
                case WebRequestType.Post:
                case WebRequestType.Soap1_1:
                case WebRequestType.Soap1_2:
                    return HttpMethod.Post;
                default:
                    throw new InvalidOperationException("Invalid WebRequestType: " + type);
            }
        }
    }

    public enum WebRequestType
    {
        Get,
        Post,
        Soap1_1,
        Soap1_2,
    }

    public enum WebRequestParamType
    {
        StandAlone,
        NameValuePair
    }

    public enum Requirement
    {
        Required,
        Optional
    }

    public class WebRequestParamAttribute : Attribute
    {
        public string WireName;
        public WebRequestParamType ParamType;
        public Requirement Requirement;
        public string DefaultValue;

        public WebRequestParamAttribute(string wireName, WebRequestParamType paramType)
        {
            WireName = wireName;
            ParamType = paramType;
            Requirement = Requirement.Required;
            DefaultValue = null;
        }

        public WebRequestParamAttribute(string wireName, WebRequestParamType paramType,
            Requirement requirement)
        {
            WireName = wireName;
            ParamType = paramType;
            Requirement = requirement;
            DefaultValue = null;
        }

        public WebRequestParamAttribute(string wireName, WebRequestParamType paramType,
            Requirement requirement, string defaultValue)
        {
            WireName = wireName;
            ParamType = paramType;
            Requirement = requirement;
            DefaultValue = defaultValue;
        }
    }

    public abstract class HttpRequestObject : XRLObject2
    {
        public abstract string GetHttpMethod();
        public abstract string GetRelativeUrl();
    }

    public abstract class WebRequestBase : HttpRequestObject
    {
        // We break a URL such as "http://ipaddr:port/xbos/billing.asmx/PurchaseHistory?..." into:
        // _basePath = "xbos/billing.asmx"    (required)
        // _operation = "PurchaseOffers"        (required)
        protected readonly string _basePath;
        protected readonly string _operation;

        private WebRequestType requestType = WebRequestType.Post;
        public WebRequestType RequestType
        {
            get { return requestType; }
            set { requestType = value; }
        }

        private bool useSSL = false;
        public bool UseSSL
        {
            get { return useSSL; }
            set { useSSL = value; }
        }

        private WebHeaderCollection headers;
        public WebHeaderCollection Headers
        {
            get { return headers; }
            set { headers = value; }
        }

        private uint xerr = HResult.S_OK;
        public uint XErr
        {
            get { return xerr; }
        }

        protected WebRequestBase(string basePath, string operation)
        {
            _basePath = RemoveLeadingTrailingSlashes(basePath);
            _operation = RemoveLeadingTrailingSlashes(operation);
        }

        public override string GetRelativeUrl()
        {
            string relativeUrl = "/" + _basePath + "/" + _operation;
            if (RequestType == WebRequestType.Get)
            {
                relativeUrl += ToQueryString();
            }
            return relativeUrl;
        }

        public override string GetHttpMethod()
        {
            return HttpMethod.FromWebRequestType(RequestType);
        }

        public void SetWebHeaders(WebHeaderCollection headers)
        {
            switch (RequestType)
            {
                case WebRequestType.Get:
                    break;
                case WebRequestType.Post:
                    headers.Add("Content-Type", "application/x-www-form-urlencoded");
                    break;
                case WebRequestType.Soap1_1:
                    headers.Add("Content-Type", "text/xml; charset=utf-8");
                    break;
                case WebRequestType.Soap1_2:
                    headers.Add("Content-Type", "application/soap+xml; charset=utf-8");
                    break;
                default: throw new InvalidOperationException("Unknown ContentType: " + RequestType);
            }
        }

        public override void WriteStream(System.IO.BinaryWriter binaryWriter)
        {
            switch (RequestType)
            {
                case WebRequestType.Get:
                    break;
                case WebRequestType.Post:
                    binaryWriter.Write(Encoding.UTF8.GetBytes(ToPostBody()));
                    break;
                default:
                    throw new Exception("WriteStream doesn't support FilterRequestType: " + RequestType);
            }
        }

        protected virtual string BuildHttpRequest(string seperator)
        {
            StringBuilder request = new StringBuilder();
            List<StringPair> list = WebRequestBase.WebRequestToList(this);

            foreach (StringPair pair in list)
            {
                request.AppendFormat("{0}={1}{2}", pair.Key, pair.Value, seperator);
            }

            String req = request.ToString();

            if (req.EndsWith(seperator))
            {
                req = req.Remove(req.Length - 1);
            }
            return req;
        }

        public virtual string ToQueryString()
        {
            return "?" + BuildHttpRequest("&");
        }

        public virtual string ToPostBody()
        {
            return BuildHttpRequest("&");
        }
        
        /// <summary>
        /// Override this method in any subclasses to provied a way to send the request
        /// </summary>
        /// <returns>True if the request is sucessful, false otherwise</returns>
        public virtual bool SendRequest()
        {
            throw new Exception("SendRequest() is not defined for " + GetType().ToString());
        }

        /// <summary>
        /// Sends this web request object to the provided address
        /// </summary>
        /// <param name="endPoint">The address to send the request</param>
        /// <returns>True if the request is sucessful, false otherwise</returns>
        public virtual bool SendRequest(IPEndPoint endPoint)
        {
            WebClient client = new WebClient();
            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);
            byte[] respData;

            this.WriteStream(writer);
            writer.Flush();

            // Build the url
            String url = String.Empty;
            if (this.UseSSL)
            {
                url = "https://" + endPoint.Address.ToString() + ":" + endPoint.Port.ToString() + GetRelativeUrl();
            }
            else
            {
                url = "http://" + endPoint.Address.ToString() + ":" + endPoint.Port.ToString() + GetRelativeUrl();
            }

            // Setup all the headers as required
            if (headers == null)
            {
                headers = new WebHeaderCollection();
            }
            if (headers["Content-Type"] == null)
            {
                SetWebHeaders(headers);
            }

            client.Headers.Add(headers);

            // Perform the request
            try
            {
                // Send the data
                respData = client.UploadData(url, GetHttpMethod(), stream.GetBuffer());
                // Check the response
                String xErrHeader = client.ResponseHeaders["X-Err"];
                if (xErrHeader != null)
                {
                    xerr = uint.Parse(xErrHeader);
                }

                if (HResult.Succeeded(xerr))
                {
                    ReadResponse(respData);
                }
            }
            catch (WebException e)
            {
                Global.RO.Fatal(e.ToString());
                return false;
            }
            return HResult.Succeeded(xerr);
        }

        /// <summary>
        /// Override this method in any subclasses to read the response data as you need
        /// </summary>
        /// <param name="responseData">The data from the response</param>
        public virtual void ReadResponse(byte[] responseData)
        {
            throw new Exception("The server returned " + responseData.Length + " bytes, but you are ignoring them. Make sure you override ReadResponse");
        }

        private static string RemoveLeadingTrailingSlashes(string source)
        {
            return source.Trim('/');
        }

        private static void WriteNameAndValue(List<StringPair> filterList, FieldInfo fieldInfo, WebRequestParamAttribute reqParam, string name, object fieldValue)
        {
            string value;
            if (fieldInfo.FieldType.IsEnum)
            {
                value = Enum.Format(fieldInfo.FieldType, Enum.Parse(
                    fieldInfo.FieldType, fieldValue.ToString()), "d");
            }
            else
            {
                value = String.Format("{0}", fieldValue);
            }

            // Stand-alone pairs are written out like: "ClientType=Zune"
            if (reqParam.ParamType == WebRequestParamType.StandAlone)
            {
                filterList.Add(new StringPair(name, value));
            }
            // NameValue pairs are written out like: "Names=Locale&Values=en-US"
            else if (reqParam.ParamType == WebRequestParamType.NameValuePair)
            {
                // If it's optional and set to the default value, don't bother writing it out
                if (reqParam.Requirement == Requirement.Optional)
                {
                    if (value == reqParam.DefaultValue)
                    {
                        return;
                    }
                }
                filterList.Add(new StringPair("Names", name));
                filterList.Add(new StringPair("Values", value));
            }
            else
            {
                throw new Exception("Unknown WebRequestParamType: " + reqParam.ParamType);
            }
        }

        /// <summary>
        /// Takes an object and extracts any WebRequest parameters fields that it contains
        /// and returns a list of the names and values of the parameters.  This function will
        /// actually work on any object that has fields with the WebRequestParam attribute
        /// and not just on a WebRequestBase object.
        /// </summary>
        /// <param name="webRequest">The object to extract parameter names and values from</param>
        /// <returns>A list of Name-Value pairs of the parameters extracted from the object</returns>
        public static List<StringPair> WebRequestToList(object webRequest)
        {
            List<StringPair> filterList = new List<StringPair>();

            Type thisType = webRequest.GetType();
            FieldInfo[] fieldInfos = thisType.GetFields(
                BindingFlags.Instance |
                BindingFlags.Public
                );

            foreach (FieldInfo fieldInfo in fieldInfos)
            {
                object[] fieldAttrs = fieldInfo.GetCustomAttributes(typeof(WebRequestParamAttribute), true);
                if (fieldAttrs.Length == 0)
                {
                    // Ignore any field not marked with a WebRequestParam attribute
                    continue;
                }
                WebRequestParamAttribute reqParam = (WebRequestParamAttribute)fieldAttrs[0];
                string name = reqParam.WireName;
                object fieldValue = fieldInfo.GetValue(webRequest);

                if (fieldValue != null)
                {
                    // Crack open Lists and Arrays and write out their contents
                    Array array = null;
                    if (fieldInfo.FieldType.IsGenericType)
                    {
                        System.Reflection.MethodInfo toArrayMeth = fieldInfo.FieldType.GetMethod("ToArray");
                        array = (Array)toArrayMeth.Invoke(fieldValue, null);
                    }
                    if (fieldInfo.FieldType.IsArray)
                    {
                        array = (Array)fieldValue;
                    }
                    if (array != null)
                    {
                        // Empty Lists/Arrays write out nothing
                        for (int i = 0; i <= array.GetUpperBound(0); i++)
                        {
                            object elem = array.GetValue(i);
                            string value = String.Format("{0}", elem);

                            WriteNameAndValue(filterList, fieldInfo, reqParam, name, elem);
                        }
                    }
                    // If it's not an array, just add the property name and value
                    else
                    {
                        WriteNameAndValue(filterList, fieldInfo, reqParam, name, fieldValue);
                    }
                }
            }

            return filterList;
        }
    }

    public abstract class WebResponseBase : XRLObject2
    {
        public string Response;

        public override void ReadFromRequest(System.IO.BinaryReader reader, UTF8Encoding enc, long len, System.Collections.Specialized.NameValueCollection queryString)
        {
            byte[] resp = reader.ReadBytes((int)len);
            Response = enc.GetString(resp);
        }

        public override string ToString()
        {
            return Response;
        }
    }

    /// <summary>
    /// Provides a base class for all filters used by the FilteWebRequest class
    /// </summary>
    public abstract class FilterBase
    {
        /// <summary>
        /// Converts a WebRequestParam attrib marked-up class into a List
        /// </summary>
        /// <returns>A List containing the name/value pairs of the class</returns>
        public virtual List<StringPair> ToList()
        {
            return WebRequestBase.WebRequestToList(this);
        }

        public void BuildFilter(System.Collections.Hashtable valueTable)
        {
            Type thisType = this.GetType();
            System.Reflection.FieldInfo[] fieldInfos = thisType.GetFields(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public
                );

            foreach (System.Reflection.FieldInfo field in fieldInfos)
            {
                System.Collections.ArrayList tmpList = (System.Collections.ArrayList)valueTable[field.Name];
                if (tmpList != null)
                {
                    string[] tmpStr = (string[])tmpList.ToArray(typeof(string));
                    if (field.FieldType.GetInterface("IList") != null)
                    {
                        Type listType = field.FieldType.GetGenericArguments()[0];
                        IList list = (IList)Activator.CreateInstance(field.FieldType);

                        foreach (String str in tmpStr)
                        {
                            Object value = null;

                            if (listType == typeof(Guid))
                            {
                                if (str == "null")
                                {
                                    value = Guid.Empty;
                                }
                                else
                                {
                                    value = new Guid(str);
                                }
                            }
                            else
                            {
                                value = Convert.ChangeType(str, listType);
                            }

                            list.Add(value);
                        }

                        field.SetValue(this, list);
                    }
                    else
                    {
                        Object value = null;

                        if (field.FieldType == typeof(Guid))
                        {
                            value = new Guid(tmpStr[0]);
                        }
                        else if (field.FieldType == typeof(DateTime))
                        {
                            value = String.Equals(tmpStr[0], "null") ? DateTime.MinValue : DateTime.Parse(tmpStr[0]);
                        }
                        else
                        {
                            value = Convert.ChangeType(tmpStr[0], field.FieldType);
                        }

                        field.SetValue(this, value);
                    }
                }
            }
        }

        /// <summary>
        /// for internal server catalog query testing
        /// </summary>
        public List<StringPair> BuildNameValuePairs(System.Collections.Hashtable valueTable)
        {
            List<StringPair> filterList = new List<StringPair>();

            Type thisType = this.GetType();
            System.Reflection.FieldInfo[] fieldInfos = thisType.GetFields(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public
                );

            foreach (System.Reflection.FieldInfo field in fieldInfos)
            {
                object[] attrs = field.GetCustomAttributes(typeof(WebRequestParamAttribute), true);
                if (attrs.Length != 0 && ((WebRequestParamAttribute)attrs[0]).ParamType == WebRequestParamType.NameValuePair)
                {
                    string name = ((WebRequestParamAttribute)attrs[0]).WireName;
                    System.Collections.ArrayList tmpList = (System.Collections.ArrayList)valueTable[name];
                    if (tmpList != null)
                    {
                        string[] tmpStr = (string[])tmpList.ToArray(typeof(string));
                        // we ignore the field.FieldType.IsArray, but rather let input valueTable decide
                        // Empty Lists/Arrays write out nothing
                        for (int i = 0; i <= tmpStr.GetUpperBound(0); i++)
                        {
                            string value = String.Format("{0}", tmpStr[i]);
                            filterList.Add(new StringPair("Names", name));
                            filterList.Add(new StringPair("Values", value));
                        }
                    }
                }
            }

            return filterList;
        }

        public string[] GetInputParamNames()
        {
            Type thisType = this.GetType();
            System.Reflection.FieldInfo[] fieldInfos = thisType.GetFields(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public
                );

            List<string> inputNames = new List<string>();

            foreach (System.Reflection.FieldInfo field in fieldInfos)
            {
                object[] attrs = field.GetCustomAttributes(typeof(WebRequestParamAttribute), true);
                if (attrs.Length != 0)
                {
                    inputNames.Add(((WebRequestParamAttribute)attrs[0]).WireName);
                }
            }
            return inputNames.ToArray();
        }
    }
    
    /// <summary>
    /// A WebRequest object that accepts a filter object and sends it in the request
    /// and then reads the response (usually an XML document) back in.
    /// </summary>
    public abstract class FilterWebRequest : WebRequestBase
    {
        protected FilterBase baseFilter = null;
        /// <summary>
        /// A reference to the base class version of the filter that was provided for this request
        /// </summary>
        public FilterBase BaseFilter
        {
            get { return baseFilter; }
        }

        protected String response;
        /// <summary>
        /// For simplicity, a FilterWebRequest just reads the request as raw UTF-8 encoded text 
        /// into a string.  This response data is accessible through this property.
        /// </summary>
        public String Response
        {
            get { return response; }
        }

        public FilterWebRequest(String basePath, String operation)
            : base(basePath, operation)
        {
        }

        public FilterWebRequest(String basePath, String operation, FilterBase filter)
            : base(basePath, operation)
        {
            this.baseFilter = filter;
        }

        protected override string BuildHttpRequest(string seperator)
        {
            // Get the base request
            StringBuilder sb = new StringBuilder(base.BuildHttpRequest(seperator));

            // If a filter was provided
            if (baseFilter != null)
            {
                // Append all the parameters from our filter
                foreach (var pair in baseFilter.ToList())
                {
                    sb.AppendFormat("{0}{1}={2}", seperator, pair.Key, pair.Value);
                }
            }

            // Then return the whole thing
            return sb.ToString().Trim(seperator[0]);
        }

        public override void ReadResponse(byte[] responseData)
        {
            this.response = Encoding.UTF8.GetString(responseData);
        }
    }
}
