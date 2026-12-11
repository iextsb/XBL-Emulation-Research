@echo off

cert2spc ".\Microsoft Root Certificate Authority.cer" ".\Microsoft Partner Root CA.cer" AuthSG.Prod.p7b

echo ---------------------------------------------
echo makectl for Production
echo ID = {ED00FAD9-1521-46DD-A68C-92D15E84BF74}
echo Purpose = Client Auth   1.3.6.1.4.1.311.30.1
echo Include = MS Root CA, MS Partner Root CA
echo Output = AuthSG.Prod.stl
echo ---------------------------------------------
..\makectl