@rem = "
@echo off
setlocal
if not /%1/==/-f/ goto :collectfiles
set _scanprv=%2
shift /1
shift /1
goto :exec
:collectfiles
set _scantmp=xmacsevtscan.tmp
set _scanprv=%temp%\xmacsevtscan.prv
@echo off > %_scanprv%
set _logshare=%1
shift /1
:next
if /%1/==// goto :exec
del %temp%\%_scantmp% 1>nul: 2>nul:
ren %_scanprv% %_scantmp% 1>nul: 2>nul:
copy %temp%\%_scantmp%+%_logshare%\%1\TUKPRXMACINH001\evtlogs\*.Application.events.txt+%_logshare%\%1\TUKPRXMACINH002\evtlogs\*.Application.events.txt %_scanprv% 1>nul: 2>nul:
shift /1
goto :next
:exec
perl -S %0 %_scanprv%
endlocal
goto :eof
" if (0);

# ----------------------------------------------------------------------------------------
# PERL script to analyze Xbox Security Gateway challenge log files
# Copyright (C) Microsoft Corporation
# ----------------------------------------------------------------------------------------

# Set up constants
    $SEC  = 1;
    $MIN  = 60 * $SEC;
    $HR   = 60 * $MIN;
    $DAY  = 24 * $HR;
# Determine breakpoint for rolling century
    my $thisYear = (localtime())[5];
    $nextCentury = int($thisYear / 100) * 100;
    $breakpoint = ($thisYear + 50) % 100;
    $nextCentury += 100 if $breakpoint < 50;

sub timegm {
    my (@date) = @_;
    if ($date[5] > 999) {
        $date[5] -= 1900;
    }
    elsif ($date[5] >= 0 && $date[5] < 100) {
        $date[5] -= 100 if $date[5] > $breakpoint;
        $date[5] += $nextCentury;
    }
    $ym = pack(C2, @date[5,4]);
    $cheat = $cheat{$ym} || &cheat(@date);
    $cheat
    + $date[0] * $SEC
    + $date[1] * $MIN
    + $date[2] * $HR
    + ($date[3]-1) * $DAY;
}

sub timelocal {
    my $t = &timegm;
    my $tt = $t;

    my (@lt) = localtime($t);
    my (@gt) = gmtime($t);
    if ($t < $DAY and ($lt[5] >= 70 or $gt[5] >= 70 )) {
	# Wrap error, too early a date
	# Try a safer date
	$tt += $DAY;
	@lt = localtime($tt);
	@gt = gmtime($tt);
    }

    my $tzsec = ($gt[1] - $lt[1]) * $MIN + ($gt[2] - $lt[2]) * $HR;

    if($lt[5] > $gt[5]) {
	$tzsec -= $DAY;
    }
    elsif($gt[5] > $lt[5]) {
	$tzsec += $DAY;
    }
    else {
	$tzsec += ($gt[7] - $lt[7]) * $DAY;
    }

    $tzsec += $HR if($lt[8]);
    
    $time = $t + $tzsec;
    @test = localtime($time + ($tt - $t));
    $time -= $HR if $test[2] != $_[2];
    $time;
}

sub cheat {
    $year = $_[5];
    $month = $_[4];
    unless ($options{no_range_check}) {
	die "Month '$month' out of range 0..11" if $month > 11 || $month < 0;
	die "Day '$_[3]' out of range 1..31"	  if $_[3] > 31 || $_[3] < 1;
	die "Hour '$_[2]' out of range 0..23"	  if $_[2] > 23 || $_[2] < 0;
	die "Minute '$_[1]' out of range 0..59" if $_[1] > 59 || $_[1] < 0;
	die "Second '$_[0]' out of range 0..59" if $_[0] > 59 || $_[0] < 0;
    }
    $guess = $^T;
    @g = gmtime($guess);
    $lastguess = "";
    $counter = 0;
    while ($diff = $year - $g[5]) {
	die "Can't handle date (".join(", ",@_).")" if ++$counter > 255;
	$guess += $diff * (363 * $DAY);
	@g = gmtime($guess);
	if (($thisguess = "@g") eq $lastguess){
	    die "Can't handle date (".join(", ",@_).")";
	    #date beyond this machine's integer limit
	}
	$lastguess = $thisguess;
    }
    while ($diff = $month - $g[4]) {
	die "Can't handle date (".join(", ",@_).")" if ++$counter > 255;
	$guess += $diff * (27 * $DAY);
	@g = gmtime($guess);
	if (($thisguess = "@g") eq $lastguess){
	    die "Can't handle date (".join(", ",@_).")";
	    #date beyond this machine's integer limit
	}
	$lastguess = $thisguess;
    }
    @gfake = gmtime($guess-1); #still being sceptic
    if ("@gfake" eq $lastguess){
        die "Can't handle date (".join(", ",@_).")";
        #date beyond this machine's integer limit
    }
    $g[3]--;
    $guess -= $g[0] * $SEC + $g[1] * $MIN + $g[2] * $HR + $g[3] * $DAY;
    $cheat{$ym} = $guess;
}


%title_id_to_title_name = 
(
    "43430008" => "Capcom & SNK EO",
    "4541001E" => "NHL 2K3",
    "46530003" => "Thousand Land",
    "49470024" => "Unreal Championship",
    "4D530017" => "MechAssault",
    "4D530027" => "Whacked! Retail Version",
    "4D530028" => "NFL Fever 2003",
    "4D530029" => "Whacked! Trial Consumer Beta",
    "4D530037" => "NFL Fever 2003 Consumer Beta",
    "4D530040" => "Whacked! Trial Version",
    "4D530043" => "PSO Consumer Beta Packin",
    "4D530044" => "Zunou Taisen Consumer Beta",
    "4D53004A" => "PSO Retail Packin",
    "5345000F" => "ToeJam and Earl III",
    "53450011" => "NFL 2K3",
    "53450013" => "NBA 2K3",
    "53450018" => "NCAA College Basketball 2K3",
    "54510010" => "MX Superfly",
    "54510011" => "MotoGP Packin Consumer Beta",
    "54510015" => "MotoGP Online Retail",
    "55530006" => "Ghost Recon",
    "56430001" => "Muzzle Flash",
    "584C0001" => "Re-Volt",
    "584C0005" => "LiveTest",
    "584C0008" => "Re-Volt",
    "54510015" => "MotoGP Online",
    "54510011" => "MotoGP Online (Beta)",
    "5553000C" => "Splinter Cell",
    "FFFE0000" => "Online Dash",
);

sub do_histogram
{
    undef @evthist;

    foreach $evt (@allevt_bytime)
    {
        if ($evt->[1] eq $_[0] && $evt->[2] eq $_[1])
        {
	        push @evthist, $evt;
	    }
    }

    return 0 if @evthist == 0;

    my $time_beg;
    my $count_max;
    my $secsperline;
    my @hist;

    for ($secsperline = 60*60; ; $secsperline *= 60)
    {
        $time_beg  = $evthist[0]->[0];
        $time_beg -= ($time_beg % $secsperline);
        $#hist     = 0;

        for ($i = 0; $i < @evthist; ++$i)
        {
            $hist[($evthist[$i]->[0] - $time_beg) / $secsperline]++;
        }

        my $nonzero = 0;

        foreach $count (@hist)
        {
            if ($count)
            {
                $nonzero++;
            }

            if ($count_max < $count)
            {
                $count_max = $count;
            }
        }

        last if ($nonzero < 500) || ($secsperline == 60 * 60);
    }

    my $needtilde = 0;

    for ($i = 0; $i < @hist; ++$i)
    {
        if ($hist[$i] == 0)
        {
            $needtilde = 1;
        }
        else
        {
            $time = $time_beg + $i * $secsperline;
            ($sec,$min,$hour,$mday,$mon,$year) = localtime $time;

            $stars = ($count_max <= 73) ? $hist[$i] : int(73.0 * $hist[$i] / $count_max);

            printf "%6d [%2d/%02d/%02d %2d:%02d:%02d]%s%s\n", $hist[$i], $mon + 1, $mday, $year % 100, $hour, $min, $sec,
                $needtilde ? "~" : " ", "*" x $stars;

            $needtilde = 0;
        }
    }

    print "\n";
}

printf "XMACS Event Log Analysis\n";

#  8,50309,11/17/2002 11:40:09 PM,XMACS,TUKPRXMACINH001,Warn,The message '50309' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_INVALID_PRINCIPAL_11(d:\xonline\private\xmacskdc\xmacsprovider.cpp 1341): XMACS:(RetrievePrincipal) Message from SN-402237322302  Addr-24.43.2.250 has invalid PPA data.  Chances are this serial number does not exist in the Genealogy database.  Please verify that this is a valid serial number by checking the Genealogy database.  If it is in the Genealogy database  then the key given by the client may not be valid.  This could be a hack attempt  please investigate.'
#  19,50315,11/17/2002 11:24:53 PM,XMACS,TUKPRXMACINH001,Warn,The message '50315' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_INACTIVE_XBOX_1(d:\xonline\private\xmacskdc\xmacspreauth.cpp 481): XMACS:(ReturnToClient) Machine SN-106854414503  PUID-0x9B1FB1FB1FEE5 is blocked.'
#  54,50311,11/17/2002 11:22:15 PM,XMACS,TUKPRXMACINH001,Warn,The message '50311' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_DOS_MAXIMUM_ALLOWANCE(d:\xonline\private\xmacskdc\xmacsprovider.cpp 1475): XMACS:(RetrievePrincipal) Machine 106854414503 from 65.33.21.23 has returned 33 times in the last hour.  This could possibly be a denial of service attack.  Please Investigate.'

#  1756,50322,11/17/2002 4:26:29 PM,XMACS,TUKPRXMACINH001,Info,The message '50322' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_PPALOADER_LOADING_INFO_2(d:\xonline\private\xmacskdc\xmacsprovider.cpp 3268): XMACS: (LoadPPAData) PPA data loading completed successfully. (126744 rows  Last loaded time of PPA data: 2002-11-17 13:26:05.000)'
#  546,50326,11/17/2002 8:25:06 PM,XMACS,TUKPRXMACINH001,Info,The message '50326' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_PUID_ATTAINED_NEW_BLOCK_1(d:\xonline\private\xmacskdc\xmacsprovider.cpp 2870): XMACS:(CXMACSProvider::GetNewPuidRange) Received 256 PUIDs starting at 0x9E04E04E04DF0.  Stored Procedure returned 0x0'
#  1464,50331,11/17/2002 5:18:24 PM,XMACS,TUKPRXMACINH001,Warn,The message '50331' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_NONUNIQUE_SERIALNUMBER_REQUEST_1(d:\xonline\private\xmacskdc\xmacspreauth.cpp 393): XMACS:(ReturnToClient) Creating machine account for non-unique serialnumber SN-300927713902  Sequence No.-2.'
#  1758,50322,11/17/2002 4:26:18 PM,XMACS,TUKPRXMACINH001,Info,The message '50322' for application 'XMACS' could not be formatted using libary(ies): ''. The log entry contains the following replacement strings:'XEVENT_XMACS_PPALOADER_LOADING_INFO_3(d:\xonline\private\xmacskdc\xmacsprovider.cpp 3143): XMACS: (LoadPPAData) Genealogy database connection established.  Now loading PPA Data.'

while (<>)
{
	next if /KerbErr: 0x25 \(KRB_AP_ERR_SKEW\)/;
	next if /KerbErr: 0x80000003 \(KDC_ERR_NO_RESPONSE\)/;
	next if /KerbErr: 0x18 \(KDC_ERR_PREAUTH_FAILED\)/;
    my($type) = /\s*\d+,\d+,\d+\/\d+\/\d+ \d+:\d+:\d+ \w+,([\w ]+),TUKPRXMACINH.*/;
    next if $type ne "XMACS";
	
    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server) = 
        /\s*\d+,50322,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),.*\(LoadPPAData\) Genealogy database connection established.  Now loading PPA Data.'/;
    if ($server)
    {
    	next;
    }

    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server,$message) = 
        /\s*\d+,50322,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),.*\(LoadPPAData\) PPA data loading completed successfully. \((.* rows  Last loaded time of PPA data: .*)\)'/;
    if ($message)
    {
    	print "$server PPA loaded $message\n";
    	next;
    }

    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server,$message) = 
        /\s*\d+,50326,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),.*\(CXMACSProvider::GetNewPuidRange\) (Received .* PUIDs starting at .*)  Stored Procedure returned 0x0'/;
    if ($message)
    {
    	print "$server $message\n";
    	next;
    }

    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server,$message) = 
        /\s*\d+,50331,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),.*Creating machine account for (non-unique serialnumber SN-.*  Sequence No.*)'/;
    if ($message)
    {
    	print "$server $message\n";
    	next;
    }

    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server,$sn,$ip,$ntimes) = 
        /\s*\d+,50311,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),Warn,.*Machine (\d+) from ([\d\.]+) has returned (\d+) times in the last hour.*/;
    if ($sn)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
    	next if $ntimes < 200;
    	if ($count_by_reset{"$sn"}++ == 0)
    	{
	    	print "$sn tried to reset key over $ntimes times an hour";
	    }
    	next;
    }

    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server,$sn,$ip) = 
        /\s*\d+,50309,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),Warn,.*Message from SN-(\d+)\s+Addr-([\d\.]+) has invalid PPA data.*/;
    if ($ip)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
    	next if substr($sn,8,2) eq "99";
	    $hour = ($ampm eq "AM" && $hour == 12) ? 0 : (($ampm eq "PM" && $hour < 12) ? $hour + 12 : $hour);
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	$count_by_genealogy{"$sn"}++;
    	push @allevt, [ $time, "BadGen", $sn ];
    	next;
    }

    my($mon,$mday,$year,$hour,$min,$sec,$ampm,$server,$sn,$puid) = 
        /\s*\d+,50315,(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+) (\w+),XMACS,(TUKPRXMACINH...),Warn,.*Machine SN-(\d+)\s+PUID-(\w+) is blocked.*/;
    if ($puid)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
	    $hour = ($ampm eq "AM" && $hour == 12) ? 0 : (($ampm eq "PM" && $hour < 12) ? $hour + 12 : $hour);
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	$count_by_ban{"$sn,$puid"}++;
    	push @allevt, [ $time, "BAN", $sn ];
    	next;
    }

	# print out anything we don't understand so far
    print $_;
}

sub evtcmp_by_time { $a->[0] <=> $b->[0] }
@allevt_bytime = sort evtcmp_by_time @allevt;

my $count = 0;
printf "\n%d Machines with Genealogy Problems\n", scalar(keys %count_by_genealogy);
foreach $l (sort { $count_by_genealogy{$b} <=> $count_by_genealogy{$a} || $a cmp $b } keys %count_by_genealogy)
{
    printf "%s %6d\n", $l, $count_by_genealogy{$l};
    if ($count++ < 5)
    {
	    do_histogram("BadGen",$l);
    }
}

my $count = 0;
printf "\n%d Blocked Machines trying\n", scalar(keys %count_by_ban);
foreach $l (sort { $count_by_ban{$b} <=> $count_by_ban{$a} || $a cmp $b } keys %count_by_ban)
{
	my( $sn,$puid ) = split(/,/, $l);
    printf "%s %s %6d\n", $sn,$puid, $count_by_ban{$l};
    if ($count < 5)
    {
	    do_histogram("BAN",$sn);
    }
    last if ($count++ == 100);
}

