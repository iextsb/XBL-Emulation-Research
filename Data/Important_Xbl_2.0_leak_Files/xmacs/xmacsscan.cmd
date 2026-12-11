@rem = "
@echo off
setlocal
if not /%1/==/-f/ goto :collectfiles
set _scanprv=%2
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

#2002/11/17 18:08:07.572|XMACS:(ReturnToClient) Machine SN-309078121702, PUID-0x9204E04E04EDA is blocked.
#2002/11/17 18:07:08.461|XMACS:(RetrievePrincipal) Message from SN-509758114302, Addr-4.42.111.99 has invalid PPA data.  Chances are this serial number does not exist in the Genealogy database.  Please verify that this is a valid serial number by checking the Genealogy database.  If it is in the Genealogy database, then the key given by the client may not be valid.  This could be a hack attempt, please investigate.
#2002/11/17 18:09:23.075|KDC Audit: AsTicket. Client: 128.193.249.11, Name: 604769321902/MACS.XBOX.COM

while (<>)
{
    my($year,$mon,$mday,$hour,$min,$sec,$sn,$ip) = 
        /\s*(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+)\.\d\d\d\|XMACS:\(RetrievePrincipal\) Message from SN-(\d+), Addr-([\d\.]+) has invalid PPA data. .*/;
    if ($ip)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
    	next if substr($sn,8,2) eq "99";
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	$count_by_genealogy{"$sn"}++;
    	push @allevt, [ $time, "BadGen", $sn ];
    	next;
    }

    my($year,$mon,$mday,$hour,$min,$sec,$sn,$puid) = 
        /\s*(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+)\.\d\d\d\|XMACS:\(ReturnToClient\) Machine SN-(\d+), PUID-(\w+) is blocked./;
    if ($puid)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	$count_by_ban{"$sn,$puid"}++;
    	push @allevt, [ $time, "BAN", $sn ];
    	next;
    }

    my($year,$mon,$mday,$hour,$min,$sec,$ip,$sn) = 
        /\s*(\d+)\/(\d+)\/(\d+) (\d+):(\d+):(\d+)\.\d\d\d\|KDC Audit: AsTicket. Client: ([\d\.]+), Name: (\d+)\/MACS.XBOX.COM/;
    if ($sn)
    {
        next if $sn eq "601364121302";
    	next if $sn eq "600935521302";
	    my $time = timegm($sec,$min,$hour,$mday,$mon-1,$year);
    	$count_by_issued{"$sn"}++;
    	push @allevt, [ $time, "Issued", $sn ];
    	next;
    }
}

sub evtcmp_by_time { $a->[0] <=> $b->[0] }
@allevt_bytime = sort evtcmp_by_time @allevt;

printf "XMACS Log Analysis\n";

my $totalbadgen = scalar(keys %count_by_genealogy);
my $totalmacs = scalar(keys %count_by_issued);
my $totalattempts = $totalmacs + $totalbadgen;
printf "\n%7.3f%% (%d out of %d) Machines had genealogy problems\n", $totalbadgen * 100.0 / $totalattempts, $totalbadgen, $totalattempts;

my $count = 0;
printf "\n%d Machines with Genealogy Problems\n", $totalbadgen;
foreach $l (sort { $count_by_genealogy{$b} <=> $count_by_genealogy{$a} || $a cmp $b } keys %count_by_genealogy)
{
	my $yww = substr( $l, 7, 3 );
	my $factory = substr( $l, 10, 2 );
   	$count_by_badgenweek{"$factory,$yww"}++;
   	$count_by_badgenfactory{"$factory"}++;
	
    printf "%s %6d\n", $l, $count_by_genealogy{$l};
    if ($count++ < 5)
    {
	    do_histogram("BadGen",$l);
    }
}

foreach $l (sort { $count_by_issued{$b} <=> $count_by_issued{$a} || $a cmp $b } keys %count_by_issued)
{
	my( $sn,$ip ) = split(/,/, $l);
	my $yww = substr( $sn, 7, 3 );
	my $factory = substr( $sn, 10, 2 );
   	$count_by_issuedweek{"$factory,$yww"}++;
   	$count_by_issuedfactory{"$factory"}++;
}

printf "\nFailure Ratio by factory\n", $totalbadgen;
foreach $factory (sort { $a cmp $b } keys %count_by_issuedfactory)
{
    printf "Factory %s had %6.2f%% failure rate (%d out of %d)\n", $factory, $count_by_badgenfactory{$factory} * 100.0 / ($count_by_issuedfactory{$factory} + $count_by_badgenfactory{$factory}), $count_by_badgenfactory{$factory}, ($count_by_issuedfactory{$factory} + $count_by_badgenfactory{$factory});
}

printf "\nFailure Ratio by factory and week\n", $totalbadgen;
foreach $l (sort { $a cmp $b } keys %count_by_issuedweek)
{
    printf "Factory,yww: %s had %6.2f%% failure rate (%d out of %d)\n", $l, $count_by_badgenweek{$l} * 100.0 / ($count_by_issuedweek{$l} + $count_by_badgenweek{$l}), $count_by_badgenweek{$l}, ($count_by_issuedweek{$l} + $count_by_badgenweek{$l});
}

my $count = 0;
printf "\n%d Blocked Machines trying\n", scalar(keys %count_by_ban);
foreach $l (sort { $count_by_ban{$b} <=> $count_by_ban{$a} || $a cmp $b } keys %count_by_ban)
{
    my( $sn,$puid ) = split(/,/, $l);
    $puidd = bighextodec($puid);
    printf "%s %s $puidd %6d\n", $sn,$puid, $count_by_ban{$l};
    if ($count < 5)
    {
	    do_histogram("BAN",$sn);
    }
    last if ($count++ == 100);
}

my $count = 0;
printf "\n%d Machine Accounts Issued\n", $totalmacs;
foreach $l (sort { $count_by_issued{$b} <=> $count_by_issued{$a} || $a cmp $b } keys %count_by_issued)
{
	my( $sn,$ip ) = split(/,/, $l);
    printf "%s %6d\n", $l, $count_by_issued{$l};
    if ($count < 5)
    {
	    do_histogram("Issued",$sn);
    }
    last if ($count++ == 100);
}

