using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class HttpRequestParameterAttribute : Attribute
    {
        public Boolean Required { get; set; }
        public String Name { get; set; }
        public String FormatString { get; set; }

        public HttpRequestParameterAttribute(String parameterName)
        {
            this.Name = parameterName;
            this.Required = false;
        }

        public String GenerateParamString(Object value)
        {
            // If we were passed a null value, just use an empty string
            if (value == null)
            {
                value = "";
            }

            if (value is Byte[])
            {
                return GenerateParamString(Convert.ToBase64String((Byte[])value));
            }

            String valueString = null;
            if (value is DateTime)
            {
                DateTime temp = (DateTime)value;
                if (FormatString != null)
                {
                    valueString = temp.ToString(FormatString);
                }
                else
                {
                    valueString = temp.ToString();
                }
            }
            else
            {
                if (FormatString != null)
                {
                    valueString = String.Format(FormatString, value);
                }
                else
                {
                    valueString = value.ToString();
                }
            }
            return GenerateParamString(valueString);
        }

        public virtual String GenerateParamString(String value) { return value; }
    }

    public class HttpQueryParameterAttribute : HttpRequestParameterAttribute
    {
        public HttpQueryParameterAttribute(String parameterName) : base(parameterName) { }

        public override string GenerateParamString(string value)
        {
            StringBuilder sb = new StringBuilder();
            if (!String.IsNullOrEmpty(Name))
            {
                sb.Append(Name);
                sb.Append("=");
            }
            sb.Append(HttpUtility.UrlEncode(value));

            return sb.ToString();
        }
    }

    public class HttpHeaderParameterAttribute : HttpRequestParameterAttribute
    {
        public String ValuePrefix { get; set; }

        public HttpHeaderParameterAttribute(String parameterName) : this(parameterName, null) { }
        public HttpHeaderParameterAttribute(String parameterName, String valuePrefix)
            : base(parameterName)
        {
            this.ValuePrefix = valuePrefix;
        }

        public override string GenerateParamString(string value)
        {
            StringBuilder sb = new StringBuilder();
            if (!String.IsNullOrEmpty(ValuePrefix))
            {
                sb.Append(ValuePrefix);
                sb.Append("=");
            }
            sb.Append(value);

            return sb.ToString();
        }
    }
}
