using System;
using Microsoft.Xrm.Sdk;

namespace PluginSamples
{
    /// <summary>
    /// Auto-generates account number on Account Create
    /// Registered on: Account, Create, PreOperation
    /// </summary>
    public class AccountNumberPlugin : PluginBase
    {
        public AccountNumberPlugin() : base(typeof(AccountNumberPlugin))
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

                // Verify that the target entity represents an account
                if (entity.LogicalName != "account")
                {
                    return;
                }

                // Generate account number if not already set
                if (!entity.Contains("accountnumber") || entity["accountnumber"] == null)
                {
                    // Generate account number with format "ACC-{GUID-first-8-chars}"
                    string accountNumber = GenerateAccountNumber();
                    entity["accountnumber"] = accountNumber;

                    localPluginContext.Trace($"Generated account number {accountNumber}");
                }
                else
                {
                    localPluginContext.Trace("Account number already set, skipping generation");
                }
            }
        }

        /// <summary>
        /// Generates an account number with format "ACC-{GUID-first-8-chars}"
        /// </summary>
        /// <returns>Generated account number</returns>
        private string GenerateAccountNumber()
        {
            string guid = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
            return $"ACC-{guid}";
        }
    }
}
