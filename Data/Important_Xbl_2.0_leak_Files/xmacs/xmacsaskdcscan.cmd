@rem = "
@echo off
setlocal
if not /%1/==/-f/ goto :collectfiles
set _scanprv=%temp%\xmacsscan.prv
copy %2+%3 %_scanprv% 1>nul: 2>nul:
shift /1
shift /1
shift /1
goto :exec
:collectfiles
set _scantmp=xmacsscan.tmp
set _scanprv=%temp%\xmacsscan.prv
@echo off > %_scanprv%
set _logshare=%1
shift /1
:next
if /%1/==// goto :exec
del %temp%\%_scantmp% 1>nul: 2>nul:
ren %_scanprv% %_scantmp% 1>nul: 2>nul:
copy %temp%\%_scantmp%+%_logshare%\%1\TUKPRXMACINH001\applogs\xmacs\*+%_logshare%\%1\TUKPRXMACINH002\applogs\xmacs\* %_scanprv% 1>nul: 2>nul:
del %target%.tmp 1>nul: 2>nul:
ren %target% %target%.tmp 1>nul: 2>nul:
copy %temp%\%_scantmp%+%_logshare%\%1\TUKPRXKDCINH001\applogs\ASKDC\*+%_logshare%\%1\TUKPRXKDCINH002\applogs\ASKDC\*+%_logshare%\%1\TUKPRXKDCINH003\applogs\ASKDC\*+%_logshare%\%1\TUKPRXKDCINH004\applogs\ASKDC\*+%_logshare%\%1\TUKPRXKDCINH005\applogs\ASKDC\*+%_logshare%\%1\TUKPRXKDCINH006\applogs\ASKDC\* %_scanprv% 1>nul: 2>nul:
shift /1
goto :next
:exec
perl -S %0 %_scanprv%
endlocal
goto :eof
" if (0);

# ----------------------------------------------------------------------------------------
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

BEGIN { unshift(@INC,"D:/Perl/lib") };
use Math::BigInt;

sub bighextodec
{
    local($_) = @_;
    $dec = Math::BigInt->new(0);
    s/^0x//g;
    s/^0X//g;
    while (length($_) > 0)
    {
        $dec = $dec * 16 + hex(substr($_,0,1));
	$_ = substr($_,1);
    }
    $_ = $dec;
    s/^\+//g;
    return "$_";
}

#2002/11/17 18:09:23.075|KDC Audit: AsTicket. Client: 128.193.249.11, Name: 604769321902/MACS.XBOX.COM
#2002/11/17 22:34:03.947|CASPrincipal::Initialize: successfully initialized principal 'SN.604769321902' with puid of 0x000998FD8FD900FB.

while (<>)
{
    my($year,$mon,$mday,$hour,$min,$sec,$sn,$puid) = 
        /\s*(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+)\.\d\d\d\|CASPrincipal::Initialize: successfully initialized principal \'SN\.(.+)\' with puid of (\w+)./;
    if ($puid)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
    	$count_by_assuccess{"$sn"}++;
    	$mapping_puid{"$sn"} = $puid;
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	push @allevt, [ $time, "ASKDC", $sn, $puid ];
    	next;
    }
    
    my($year,$mon,$mday,$hour,$min,$sec,$ip,$sn) = 
        /\s*(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+)\.\d\d\d\|KDC Audit: AsTicket. Client: ([\d\.]+), Name: (\d+)\/MACS.XBOX.COM/;
    if ($sn)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
    	$count_by_xmacs{"$sn"}++;
    	if ($count_by_sn_ip{"$sn,$ip"}++ == 0)
    	{
    	    $count_ip_by_sn{"$sn"}++;
    	}
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	push @allevt, [ $time, "XMACS", $sn, $ip ];
    	next;
    }
}

sub evtcmp_by_time { $a->[0] <=> $b->[0] }
@allevt_bytime = sort evtcmp_by_time @allevt;

printf STDERR "XMACS/ASKDC EEPROM Duplication Analysis\n";

foreach $sn (sort { $count_ip_by_sn{$b} <=> $count_ip_by_sn{$a} } keys %count_by_xmacs)
{
    if ($count_by_xmacs{$sn} >= 3 && $count_ip_by_sn{$sn} >= 2)
    {
        $xmacsagain = 0;
        $prev = "XMACS";
        foreach $evt (@allevt_bytime)
        {
            if ($evt->[2] eq $sn)
            {
                if (($prev eq "ASKDC") && ($evt->[1] eq "XMACS"))
                {
                    $xmacsagain++;
                }
                $prev = $evt->[1];
    	    }
        }
        if ($xmacsagain >= 3)
        {
            printf "%s\n", $mapping_puid{$sn};
            printf STDERR "\n%s %s XMACS:%5d ASKDC:%5d XMACS hit after ASKDC:%d\n", $sn,$mapping_puid{$sn},$count_by_xmacs{$sn},$count_by_assuccess{$sn},$xmacsagain;
            foreach $evt (@allevt_bytime)
            {
                if ($evt->[2] eq $sn)
                {
                    ($sec,$min,$hour,$mday,$mon,$year) = localtime $evt->[0];
                    printf STDERR "%02d/%02d/%04d %02d:%02d:%02d %s %s\n", $mon+1, $mday, $year, $hour, $min, $sec, $evt->[1],$evt->[3];
        	    }
            }
        }
    }
}

