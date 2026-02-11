namespace MyTemplaceX.API.Bootstrap
{
    public static class SwaggerExtensions
    {
        public static WebApplicationBuilder AddSwagger(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.AddSwaggerGen(c =>
            {
                c.CustomSchemaIds(type => type.FullName);
                c.IgnoreObsoleteActions();
                c.SupportNonNullableReferenceTypes();

                // Ignore actions with IFormFile to avoid Swagger generation errors
                c.DocInclusionPredicate((_, apiDesc) =>
                {
                    // Skip the upload endpoint in Swagger documentation
                    if (apiDesc.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor actionDescriptor)
                    {
                        if (actionDescriptor.ControllerName == "Documents" && actionDescriptor.ActionName == "UploadDocument")
                        {
                            return false;
                        }
                        // Skip the import endpoint in Swagger documentation
                        if (actionDescriptor.ControllerName == "DynamicTables" && actionDescriptor.ActionName == "ImportDynamicTableRecords")
                        {
                            return false;
                        }
                        if (actionDescriptor.ControllerName == "WorkflowDocumentTemplates" && (actionDescriptor.ActionName == "CreateTemplate" || actionDescriptor.ActionName == "UpdateTemplate"))
                        {
                            return false;
                        }
                    }

                    return true;
                });
            });

            return builder;
        }
    }
}
