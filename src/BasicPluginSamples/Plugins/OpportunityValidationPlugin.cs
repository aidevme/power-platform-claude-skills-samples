using System;
using Microsoft.Xrm.Sdk;

namespace PluginSamples
{
    /// <summary>
    /// Multi-stage plugin for Opportunity Create
    /// PreValidation: Validates estimated value is greater than 0
    /// PreOperation: Calculates discount and sets actual value
    /// Registered on: Opportunity, Create, PreValidation (10) and PreOperation (20)
    /// </summary>
    public class OpportunityValidationPlugin : PluginBase
    {
        // Discount rate: 10%
        private const decimal DISCOUNT_RATE = 0.10m;

        public OpportunityValidationPlugin() : base(typeof(OpportunityValidationPlugin))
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

                localPluginContext.Trace($"Executing for entity {entity.LogicalName}, Stage {context.Stage}");

                // Verify that the target entity represents an opportunity
                if (entity.LogicalName != "opportunity")
                {
                    return;
                }

                // Execute different logic based on the stage
                switch (context.Stage)
                {
                    case 10: // PreValidation
                        ExecutePreValidation(entity, localPluginContext);
                        break;

                    case 20: // PreOperation
                        ExecutePreOperation(entity, localPluginContext);
                        break;

                    default:
                        localPluginContext.Trace($"Unexpected stage {context.Stage}");
                        break;
                }
            }
        }

        /// <summary>
        /// PreValidation stage: Validate estimated value is greater than 0
        /// </summary>
        private void ExecutePreValidation(Entity opportunity, ILocalPluginContext localPluginContext)
        {
            localPluginContext.Trace("Starting validation");

            // Check if estimatedvalue is present
            if (!opportunity.Contains("estimatedvalue"))
            {
                localPluginContext.Trace("estimatedvalue not provided, skipping validation");
                return;
            }

            // Get the estimated value
            Money estimatedValue = opportunity.GetAttributeValue<Money>("estimatedvalue");

            if (estimatedValue == null)
            {
                throw new InvalidPluginExecutionException(
                    "Estimated value cannot be null. Please provide a valid estimated value for the opportunity.");
            }

            // Validate that estimated value is greater than 0
            if (estimatedValue.Value <= 0)
            {
                throw new InvalidPluginExecutionException(
                    $"Estimated value must be greater than 0. Current value: {estimatedValue.Value}");
            }

            localPluginContext.Trace($"Validation passed. Estimated value: {estimatedValue.Value}");
        }

        /// <summary>
        /// PreOperation stage: Calculate discount and set actual value
        /// </summary>
        private void ExecutePreOperation(Entity opportunity, ILocalPluginContext localPluginContext)
        {
            localPluginContext.Trace("Starting pre-operation logic");

            // Check if estimatedvalue is present
            if (!opportunity.Contains("estimatedvalue"))
            {
                localPluginContext.Trace("estimatedvalue not provided, skipping calculation");
                return;
            }

            // Get the estimated value
            Money estimatedValue = opportunity.GetAttributeValue<Money>("estimatedvalue");

            if (estimatedValue != null && estimatedValue.Value > 0)
            {
                // Calculate discount amount
                decimal discountAmount = estimatedValue.Value * DISCOUNT_RATE;
                decimal actualValue = estimatedValue.Value - discountAmount;

                // Set the actual value (or use a custom field like new_actualvalue)
                opportunity["new_actualvalue"] = new Money(actualValue);
                opportunity["new_discountamount"] = new Money(discountAmount);

                localPluginContext.Trace($"Calculated values - Estimated: {estimatedValue.Value}, Discount: {discountAmount}, Actual: {actualValue}");
            }
        }
    }
}
