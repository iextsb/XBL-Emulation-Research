using System;

namespace xonline.server.download.test.stress 
{
	/// <summary>
	/// Summary description for Class1.
	/// </summary>
	class XdsStressClient
	{
		/// <summary>
		/// The main entry point for the application.
		/// </summary>
		[STAThread]
		static void Main(string[] args)
		{
            bool bRun = true;
            long suc_ref = 0;
            long suc_log = 0;
            long suc_icmp = 0;
            long suc_total = 0;

            long fail_ref = 0;
            long fail_icmp = 0;
            long fail_log = 0;
            long fail_total = 0;

            long timeout = 0;

            long lifetime = 0;

            long total = 0;

            string output = "";

            StressMgr sm = new StressMgr( args[0] );

            while ( bRun )
            {
                switch( Console.Read() )
                {
                    case 'a':
                    {
                        sm._stats.GetStats( ref suc_ref, ref suc_icmp, ref suc_log, ref fail_ref, ref fail_icmp, ref fail_log, ref timeout, ref lifetime );
                        suc_total = suc_ref + suc_icmp + suc_log;
                        fail_total = fail_ref + fail_icmp + fail_log;

                        total = suc_total + fail_total + timeout;

                        output =  "\nSuccess Reflect    -->  " + (suc_ref/lifetime).ToString() + " per second,  Total:  " + suc_ref.ToString() + "\n";
                        output += "Success ICMP       -->  " + (suc_icmp/lifetime).ToString() + " per second,  Total:  " + suc_icmp.ToString() + "\n";
                        output += "Success LOG        -->  " + (suc_log/lifetime).ToString() + " per second,  Total:  " + suc_log.ToString() + "\n";
                        output += "Success            -->  " + (suc_total/lifetime).ToString() + " per second,  Total:  " + suc_total.ToString() + "\n";
                        output += "Failed  Reflect    -->  " + (fail_ref/lifetime).ToString() + " per second,  Total:  " + fail_ref.ToString() + "\n";
                        output += "Failed  ICMP       -->  " + (fail_icmp/lifetime).ToString() + " per second,  Total:  " + fail_icmp.ToString() + "\n";
                        output += "Failed  LOG        -->  " + (fail_log/lifetime).ToString() + " per second,  Total:  " + fail_log.ToString() + "\n";
                        output += "Failed             -->  " + (fail_total/lifetime).ToString() + " per second,  Total:  " + fail_total.ToString() + "\n";
                        output += "Timeout            -->  " + (timeout/lifetime).ToString() + " per second,  Total:  " + timeout.ToString() + "\n";
                        output += "Total              -->  " + (total/lifetime).ToString() + " per second,  Total:  " + total.ToString() + "\n";

                        Console.Write( output );
                    }
                        break;
                    case 'b':
                    {
                        sm._stats.GetStats( ref suc_ref, ref suc_icmp, ref suc_log, ref fail_ref, ref fail_icmp, ref fail_log, ref timeout, ref lifetime );
                        suc_total = suc_ref + suc_icmp + suc_log;
                        fail_total = fail_ref + fail_icmp + fail_log;

                        total = suc_total + fail_total + timeout;

                        output =  "\nSuccess -->  " + (suc_total/lifetime).ToString() + " per second,  Total:  " + suc_total.ToString() + "\n";
                        output += "Failed  -->  " + (fail_total/lifetime).ToString() + " per second,  Total:  " + fail_total.ToString() + "\n";
                        output += "Timeout -->  " + (timeout/lifetime).ToString() + " per second,  Total:  " + timeout.ToString() + "\n";
                        output += "Total   -->  " + (total/lifetime).ToString() + " per second,  Total:  " + total.ToString() + "\n";


                        Console.Write( output );
                    }
                        break;
                    case 'q':
                    {
                        bRun = false;
                    }
                        break;
                }
            }

            sm.Close();
            sm._stats.GetStats( ref suc_ref, ref suc_icmp, ref suc_log, ref fail_ref, ref fail_icmp, ref fail_log, ref timeout, ref lifetime );

            suc_total = suc_ref + suc_icmp + suc_log;
            fail_total = fail_ref + fail_icmp + fail_log;

            total = suc_total + fail_total + timeout;

            output =  "\nSuccess Reflect    -->  " + (suc_ref/lifetime).ToString() + " per second,  Total:  " + suc_ref.ToString() + "\n";
            output +=  "Success ICMP       -->  " + (suc_icmp/lifetime).ToString() + " per second,  Total:  " + suc_icmp.ToString() + "\n";
            output +=  "Success LOG        -->  " + (suc_log/lifetime).ToString() + " per second,  Total:  " + suc_log.ToString() + "\n";
            output +=  "Success            -->  " + (suc_total/lifetime).ToString() + " per second,  Total:  " + suc_total.ToString() + "\n";
            output += "Failed  Reflect    -->  " + (fail_ref/lifetime).ToString() + " per second,  Total:  " + fail_ref.ToString() + "\n";
            output += "Failed  ICMP       -->  " + (fail_icmp/lifetime).ToString() + " per second,  Total:  " + fail_icmp.ToString() + "\n";
            output += "Failed  LOG        -->  " + (fail_log/lifetime).ToString() + " per second,  Total:  " + fail_log.ToString() + "\n";
            output += "Failed             -->  " + (fail_total/lifetime).ToString() + " per second,  Total:  " + fail_total.ToString() + "\n";
            output += "Timeout            -->  " + (timeout/lifetime).ToString() + " per second,  Total:  " + timeout.ToString() + "\n";
            output += "Total              -->  " + (total/lifetime).ToString() + " per second,  Total:  " + total.ToString() + "\n";

            Console.Write( output );

        }
	}
}
