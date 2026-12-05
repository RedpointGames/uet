namespace Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter
{
    using System;

    public class PartnerCenterException : Exception
    {
        public PartnerCenterException()
            : base("A Partner Center operation failed.")
        {
        }
    }
}
