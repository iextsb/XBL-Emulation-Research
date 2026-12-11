REM This recreates all of the generated wsdl files.  Make sure to sd edit them first.
REM Usage: RunWsdl XblobOrServerName

wsdl http://%1:13374/testfdxstswcf/Simple.svc /namespace:ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Simple /out:Simple.wsdl.cs
wsdl http://%1:13374/testfdxstswcf/Attribute.svc /namespace:ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Attribute /out:Attribute.wsdl.cs
wsdl http://%1:13374/testfdxstswcf/WebConfig.svc /namespace:ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.WebConfig /out:WebConfig.wsdl.cs
wsdl http://%1:13374/testfdxstswcf/Mixed.svc /namespace:ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Mixed /out:Mixed.wsdl.cs
wsdl http://%1:13374/testfdxstswcf/MixedOverride.svc /namespace:ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.MixedOverride /out:MixedOverride.wsdl.cs
wsdl http://%1:13374/testfdxstswcf/Code.svc /namespace:ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Code /out:Code.wsdl.cs


