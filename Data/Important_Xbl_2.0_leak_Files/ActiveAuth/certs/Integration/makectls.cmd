@echo off

cert2spc ".\Microsoft Testing Root Certificate Authority.cer" ".\Microsoft Partner Root CA.cer" AuthSG.Int.p7b

echo ---------------------------------------------
echo makectl for Integration
echo ID = {ED00FAD9-1521-46DD-A68C-92D15E84BF73}
echo Purpose = Client Auth   1.3.6.1.4.1.311.30.1
echo Include = MS Testing Root, MS Partner Root
echo Output = AuthSG.Int.stl
echo ---------------------------------------------
..\makectl