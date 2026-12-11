using System.Runtime.InteropServices;
using xonline.common.mgmt;


[assembly: XomAreaDefinition(XomAreaName.TestUtilities)]


namespace xonline.common.service 
{
    [ComVisible(false)]
    public class Utils
    {
        //
        // Format binary data in hex and ascii representations
        //
        public static void OutputHexBytes(byte[] data)
        {
            string  line;            

            if (null != data)
            {
                line = "";
                foreach (byte b in data)
                {                
                    System.Console.Write(b.ToString("x2") + " ");
                    if (b >= 0x21 && b <= 0x7e)
                    {
                        line += (char)b;
                    }
                    else
                    {
                        line += '.';
                    }

                    if (line.Length == 16)
                    {
                        System.Console.WriteLine(line);
                        line = "";
                    }
                }                       

                // Need to write the last ascii line
                line = line.PadLeft((16 - line.Length) * 3 + line.Length);
                System.Console.WriteLine(line);
            }
            else
            {
                System.Console.WriteLine("data is null");                
            }           
        }

        //
        // Print a string containing newlines to the console window
        //
        public static void WriteLines(string str)
        {
            string     delimiter = "\n";
            string []  lines = str.Split(delimiter.ToCharArray());

            foreach (string s in lines)
            {
                System.Console.WriteLine(s);
            }
        }
    }
}

