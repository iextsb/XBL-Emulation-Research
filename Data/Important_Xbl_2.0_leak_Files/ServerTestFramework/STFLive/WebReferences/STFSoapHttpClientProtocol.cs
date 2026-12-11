//This takes a SoapHttpClientProtocol and automatically sets the URL based on the current environment.

//        !!
//!! SUPER IMPORTANT !!
//        !!
//After you generate the reference.cs file, you MUST do 2 things:

//1: change the base class from System.Web.Services.Protocols.SoapHttpClientProtocol to ServerTestFramework.Web.STFSoapHttpClientProtocol

//2: Alter the this.Url line to use ComputeUrl.
//For example:
//  this.Url = "http://xewbcaiis001:12000/signature/signature.asmx";
//becomes:
//  this.ComputeUrl("wcsignature", "/signature/signature.asmx");

//3: Add the correct namespace 
// namespace ServerTestFramework.Web.<YourComponent>

using ServerTestFramework;

namespace ServerTestFramework.Web
{
    public class STFSoapHttpClientProtocol: System.Web.Services.Protocols.SoapHttpClientProtocol
    {
        public void ComputeUrl(string component, string path)
        {
            System.Net.IPEndPoint ep=Global.XEnv.GetVirtualInterface(component);
            string serverName="http://"+ep.Address+":"+ep.Port;

            Url=serverName+path;
        }
    }
}