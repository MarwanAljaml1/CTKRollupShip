using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using System;

namespace CTKRollupShip
{


    public class RecalculateShippedQtyRollup : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            var context = (IPluginExecutionContext)
                serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (!context.InputParameters.Contains("Target") ||
                !(context.InputParameters["Target"] is Entity))
                return;

            var target = (Entity)context.InputParameters["Target"];

            // Ensure this runs only on Delivery entity
            if (target.LogicalName != "ctkyelo_materialrequestlinedelivery") 
                return;

            // Post Image is REQUIRED
            var postImage = context.PostEntityImages.Contains("PostImage")
                ? context.PostEntityImages["PostImage"]
                : null;

            if (postImage == null)
                return;

            // Check Status = Shipped
            if (!postImage.Contains("ctkyelo_linestatusreason"))
                return;

            var status = postImage.GetAttributeValue<OptionSetValue>("ctkyelo_linestatusreason");
            if (status == null || status.Value != 573850001) // Shipped
                return;

            // Get Parent Line
            if (!postImage.Contains("ctkyelo_line"))
                return;

            var lineRef = postImage.GetAttributeValue<EntityReference>("ctkyelo_line");
            if (lineRef == null)
                return;

            var serviceFactory = (IOrganizationServiceFactory)
                serviceProvider.GetService(typeof(IOrganizationServiceFactory));

            var service = serviceFactory.CreateOrganizationService(context.UserId);

            // 🔥 Force Rollup Recalculation
            var rollupRequest = new CalculateRollupFieldRequest
            {
                Target = new EntityReference("ctkyelo_line", lineRef.Id),
                FieldName = "ctkyelo_shippedquantity"
            };

            service.Execute(rollupRequest);
        }
    }

}
