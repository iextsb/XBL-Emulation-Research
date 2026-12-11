@echo off

cert2spc ".\Microsoft Testing Root Certificate Authority.cer" ".\StsFDTestRoot.cer" ".\StsFDTestRootNonCTL.cer" ".\Microsoft Partner Root CA.cer" AuthSG.Test.p7b

echo ---------------------------------------------
echo makectl for Test
echo ID = {ED00FAD9-1521-46DD-A68C-92D15E84BF72}
echo Purpose = Client Auth   1.3.6.1.4.1.311.30.1
echo Include = MS Testing Root, StsFDTestRoot, MS Partner Root
echo Output = AuthSG.Test.stl
echo ---------------------------------------------
..\makectl