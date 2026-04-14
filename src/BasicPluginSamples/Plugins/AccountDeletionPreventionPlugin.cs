using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace PluginSamples
{
    /// <summary>
    /// Interface for checking account-related opportunities
    /// </summary>
    public interface IOpportunityChecker
    {
        bool HasRelatedOpportunities(IOrganizationService service, Guid accountId);
    }

    /// <summary>
    /// Default implementation of opportunity checker
    /// </summary>
    public class OpportunityChecker : IOpportunityChecker
    {
        public bool HasRelatedOpportunities(IOrganizationService service, Guid accountId)
        {
            var query = new QueryExpression("opportunity")
            {
                ColumnSet = new ColumnSet("opportunityid"),
                Criteria = new FilterExpression
                {
                    Conditions =
                    {
                        new ConditionExpression("parentaccountid", ConditionOperator.Equal, accountId)
                    }
                },
                TopCount = 1
            };

            EntityCollection results = service.RetrieveMultiple(query);
            return results.Entities.Count > 0;
        }
    }

    /// <summary>
    /// Prevents account deletion if related opportunities exist
    /// Registered on: Account, Delete, PreValidation
    /// </summary>
    public class AccountDeletionPreventionPlugin : PluginBase
    {
        private readonly IOpportunityChecker _opportunityChecker;

        // Constructor for dependency injection (used in tests)
        public AccountDeletionPreventionPlugin(IOpportunityChecker opportunityChecker) 
            : base(typeof(AccountDeletionPreventionPlugin))
        {
            _opportunityChecker = opportunityChecker ?? throw new ArgumentNullException(nameof(opportunityChecker));
        }

        // Parameterless constructor for Dataverse (required)
        public AccountDeletionPreventionPlugin() : this(new OpportunityChecker())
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
                context.InputParameters["Target"] is EntityReference)
            {
                // Obtain the target entity reference from the input parameters
                EntityReference targetRef = (EntityReference)context.InputParameters["Target"];

                localPluginContext.Trace($"Executing for entity {targetRef.LogicalName} with id {targetRef.Id}");

                // Verify that the target entity represents an account
                if (targetRef.LogicalName != "account")
                {
                    return;
                }

                // Get organization service
                var service = localPluginContext.PluginUserService;

                // Check if the account has related opportunities
                bool hasOpportunities = _opportunityChecker.HasRelatedOpportunities(service, targetRef.Id);

                if (hasOpportunities)
                {
                    localPluginContext.Trace("Account has related opportunities, preventing deletion");
                    
                    throw new InvalidPluginExecutionException(
                        "Cannot delete this account because it has related opportunities. " +
                        "Please close or delete all related opportunities before deleting the account.");
                }

                localPluginContext.Trace("Account has no related opportunities, allowing deletion");
            }
        }
    }
}
