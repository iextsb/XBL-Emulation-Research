
function Create-PFX ($eku, $subject, $issuer, $filename)
{

makecert -a SHA1 -eku "$eku" -n "CN=$subject" -sky AT_KEYEXCHANGE -sv "$filename.pvk" -ic "$issuer.cer" -iv "$issuer.pvk" "$filename.cer"
#cert2spc "$filename.cer" "$filename.p7b"
.\pvk2pfx -pvk "$filename.pvk" -spc "$filename.cer" -pfx "$filename.pfx" -f

}

# make root
makecert -a SHA1 -cy authority -n "CN=StsFDTest Root" -r -sv StsFDTestRoot.pvk StsFDTestRoot.cer

# create EKU case certs
Create-PFX "1.3.6.1.5.5.7.3.2" "urn:wp-ac-hash:L5FsCJoSgWgrYu54r2/r0i2hh4XQNBVQiRZZjIbkrCo=" "StsFDTestRoot" "StsFDTest_NoEKU"
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.1" "urn:wp-ac-hash:mVNfjHYr4/VErR2ttCEYYGnoRI1SbBVp677hjuqv1mA=" "StsFDTestRoot" "StsFDTest_TestEKU"
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.2" "urn:wp-ac-hash:PJeK2YYI4G5ay40QssaeHurVlQeNIKNuBOUAjmVIPs0=" "StsFDTestRoot" "StsFDTest_RetEKU"
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.5" "urn:wp-ac-hash:wGiOddKxS1E81jZMTH1qmNEKz595wOJUQ2c4/M9xDNE=" "StsFDTestRoot" "StsFDTest_DevEKU"
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.1,1.3.6.1.4.1.311.71.1.2" "urn:wp-ac-hash:ZTnlRclUaN6KB55OqsVNL3MZCohcvdvwAIFGiHEdj9A=" "StsFDTestRoot" "StsFDTest_MultiEKU"
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.1.1" "urn:wp-ac-hash:f0Yi6aA/Junn2t19r3OzxJ6AJ4vXlfgs9iCTizDmshg=" "StsFDTestRoot" "StsFDTest_ChildEKU"
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.2" "StsFDTest Bad Subject" "StsFDTestRoot" "StsFDTest_BadSubject"

# create non-CTL, yet trusted root
makecert -a SHA1 -cy authority -n "CN=StsFDTest Root NonCTL" -r -sv StsFDTestRootNonCTL.pvk StsFDTestRootNonCTL.cer

# create non-CTL case cert (has EKU)
Create-PFX "1.3.6.1.5.5.7.3.2,1.3.6.1.4.1.311.71.1.1" "urn:wp-ac-hash:Hhf7F88wthM8dYdmJNsCKzRrSQj8W46wxVP/ZLmni04=" "StsFDTestRootNonCTL" "StsFDTest_NonCTLEKU"