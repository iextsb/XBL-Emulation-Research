using System;
using System.Collections;

namespace ServerTestFramework.Runner
{
    public class RunningAverage
    {
        int length;
        int validData;
        int nextWritePosition;
        double[] data;

        public RunningAverage(int length)
        {
            this.length=length;
            data=new double[length];
            validData=0;
            nextWritePosition=0;
        }

        public void Add(double val)
        {
            data[nextWritePosition++]=val;
            if (nextWritePosition>=length)
                nextWritePosition=0;
            if (validData<length)
                validData++;
        }

        public void Add(float val)
        {
            Add((double)val);
        }

        public double Get()
        {
            int i;
            double avg=0;

            if (validData==0)
                return 0;

            for (i=0; i<validData; i++)
                avg+=data[i];
            return avg/validData;
        }
    }
}
