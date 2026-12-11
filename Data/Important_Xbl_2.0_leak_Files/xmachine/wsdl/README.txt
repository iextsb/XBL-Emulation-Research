XMachine.wsdl: WSDL File
   Update the wsdl file: for example by browsing to http://<xblob-ip>:13050/xmachine/xmachine.asmx right-click "Service Description" and Save Target As XMachine.wsdl

codegenProxy.cmd: wsdl.exe command line to re-generate the Soap proxy code
   Just execute codegenProxy.cmd from the command line

XMachineSoap.cs: XMachine Proxy code
   Proxy code for calling XMachine FD methods (at least the ones exposed via xmachine.asmx)

XMachineSoapXBL.cs: A wrapper for XMachine (implemented in XMachineSoap.cs)
   Takes care of calling the right XMachine machine rather than the one hardcoded in XMachineSoap.cs.  
