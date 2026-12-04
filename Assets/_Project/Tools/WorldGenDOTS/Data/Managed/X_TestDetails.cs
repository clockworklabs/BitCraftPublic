using System;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Managed
{
    public class XTestDetails
    {
        private string _testName;
        public string TestName => _testName;

        private DateTime _testStartTime_Managed;
        public DateTime TestStartTime_Managed => _testStartTime_Managed;

        private DateTime _testStartTime_DOTS;
        public DateTime TestStartTime_DOTS => _testStartTime_DOTS;

        private DateTime _testEndTime_Managed;
        public DateTime TestEndTime_Managed => _testEndTime_Managed;

        private DateTime _testEndTime_DOTS;
        public DateTime TestEndTime_DOTS => _testEndTime_DOTS;

        private TimeSpan _testDuration_Managed;
        public TimeSpan TestDuration_Managed => _testDuration_Managed;

        private TimeSpan _testDuration_DOTS;
        public TimeSpan TestDuration_DOTS => _testDuration_DOTS;


        public XTestDetails()
        {

        }

        public XTestDetails(string testName)
        {
            _testName = testName;
        }

        public void SetName(string testName)
        {
            _testName = testName;
        }

        public void SetStartTime_Managed()
        {
            _testStartTime_Managed = DateTime.UtcNow;
        }

        public void SetStartTime_DOTS()
        {
            _testStartTime_DOTS = DateTime.UtcNow;
        }

        public void SetDuration_Managed()
        {
            _testEndTime_Managed = DateTime.UtcNow;
            _testDuration_Managed = _testEndTime_Managed.Subtract(_testStartTime_Managed);
        }

        public void SetDuration_DOTS()
        {
            _testEndTime_DOTS = DateTime.UtcNow;
            _testDuration_DOTS = _testEndTime_DOTS.Subtract(_testStartTime_DOTS);
        }
    }
}