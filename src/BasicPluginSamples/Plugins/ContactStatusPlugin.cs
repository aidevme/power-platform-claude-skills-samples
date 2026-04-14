using System;
using Microsoft.Xrm.Sdk;

namespace PluginSamples
{
    /// <summary>
    /// Tracks contact status changes and sets modified reason
    /// Registered on: Contact, Update, PreOperation
    /// Filtering Attributes: statuscode
    /// Requires PreImage: "PreImage" with statuscode
    /// </summary>
    public class ContactStatusPlugin : PluginBase
    {
        public ContactStatusPlugin() : base(typeof(ContactStatusPlugin))
        {
        }

        protected override void ExecuteDataversePlugin(ILocalPluginContext localPluginContext)
        {
            if (localPluginContext == null)
            {
                throw new ArgumentNullException(nameof(localPluginContext));
            }

            var context = localPluginContext.PluginExecutionContext;

            // The InputParameters collection contains all the data passed in the message request
            if (context.InputParameters.Contains("Target") &&
                context.InputParameters["Target"] is Entity)
            {
                // Obtain the target entity from the input parameters
                Entity entity = (Entity)context.InputParameters["Target"];

                localPluginContext.Trace($"Executing for entity {entity.LogicalName}");

                // Verify that the target entity represents a contact
                if (entity.LogicalName != "contact")
                {
                    return;
                }

                // Check if statuscode is being updated
                if (!entity.Contains("statuscode"))
                {
                    localPluginContext.Trace("statuscode not in Target, plugin should not have fired due to filtering attributes");
                    return;
                }

                // Get the PreImage to compare old value
                Entity preImage = null;
                if (context.PreEntityImages.Contains("PreImage"))
                {
                    preImage = context.PreEntityImages["PreImage"];
                    localPluginContext.Trace("PreImage found");
                }
                else
                {
                    localPluginContext.Trace("Warning - PreImage not found. Register this plugin with PreImage named 'PreImage'");
                    // Continue anyway, we can still set the modified reason based on Target
                }

                // Get old and new status codes
                OptionSetValue oldStatus = preImage != null && preImage.Contains("statuscode") 
                    ? (OptionSetValue)preImage["statuscode"] 
                    : null;
                OptionSetValue newStatus = (OptionSetValue)entity["statuscode"];

                // Build the modified reason message
                string modifiedReason;
                if (oldStatus != null)
                {
                    modifiedReason = $"Status changed from {GetStatusCodeLabel(oldStatus.Value)} ({oldStatus.Value}) to {GetStatusCodeLabel(newStatus.Value)} ({newStatus.Value})";
                    localPluginContext.Trace($"Status changed from {oldStatus.Value} to {newStatus.Value}");
                }
                else
                {
                    modifiedReason = $"Status set to {GetStatusCodeLabel(newStatus.Value)} ({newStatus.Value})";
                    localPluginContext.Trace($"Status set to {newStatus.Value}");
                }

                // Set the custom field modifiedreason
                // Note: In real scenario, this field must exist in the Contact entity
                // You may need to create a custom field like "new_modifiedreason"
                entity["new_modifiedreason"] = modifiedReason;

                localPluginContext.Trace($"Set modifiedreason to '{modifiedReason}'");
            }
        }

        /// <summary>
        /// Gets a friendly label for common contact status codes
        /// In production, you would retrieve actual metadata labels
        /// </summary>
        /// <param name="statusCode">Status code value</param>
        /// <returns>Friendly label</returns>
        private string GetStatusCodeLabel(int statusCode)
        {
            // Common contact status codes
            switch (statusCode)
            {
                case 1: return "Active";
                case 2: return "Inactive";
                default: return "Unknown";
            }
        }
    }
}
