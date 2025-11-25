using Sitecore.Configuration;
using Sitecore.Data;
using Sitecore.Diagnostics;
using Sitecore.Globalization;
using Sitecore.Shell.Framework.CommandBuilders;
using Sitecore.Shell.Framework.Commands;
using Sitecore.Web.UI.HtmlControls;
using Sitecore.Web.UI.Sheer;
using Sitecore.Workflows;
using Sitecore;
using Sitecore.Data.Items;

namespace Konabos.Commands.Workflow.UI
{
    /*
     * This class is copy/pasted from Sitecore workflow command, only line 44 has been modified.
     */
    public class ShowWorkflowCommands : Sitecore.Shell.Framework.Commands.ContentEditor.ShowWorkflowCommands
    {
        public override void Execute(CommandContext context)
        {
            Assert.ArgumentNotNull((object)context, nameof(context));
            string parameter1 = context.Parameters["database"];
            string parameter2 = context.Parameters["id"];
            string parameter3 = context.Parameters["language"];
            string parameter4 = context.Parameters["version"];
            Database database = Factory.GetDatabase(parameter1);
            if (database == null)
                return;
            Item obj = database.GetItem(parameter2, Language.Parse(parameter3), Sitecore.Data.Version.Parse(parameter4));
            if (obj == null)
                return;
            IWorkflow workflow = obj.Database.WorkflowProvider.GetWorkflow(obj);
            if (workflow == null)
                return;
            WorkflowCommand[] workflowCommandArray = WorkflowFilterer.FilterVisibleCommands(workflow.GetCommands(obj), obj);
            if (workflowCommandArray == null || workflowCommandArray.Length == 0)
                return;
            Menu contextMenu = new Menu();
            SheerResponse.DisableOutput();
            foreach (WorkflowCommand command in workflowCommandArray)
            {
                string click = new WorkflowCommandBuilder(obj, workflow, command).ToString();
                //contextMenu.Add("C" + command.CommandID, command.DisplayName, command.Icon, string.Empty, click, false, string.Empty, MenuItemType.Normal).Disabled = !WorkflowUIHelper.IsWorkflowUiCommandsEnabled(obj);
                contextMenu.Add("C" + command.CommandID, command.DisplayName, command.Icon, string.Empty, click, false, string.Empty, MenuItemType.Normal).Disabled = !IsWorkflowUiCommandsEnabled(obj);
            }
            SheerResponse.EnableOutput();
            SheerResponse.ShowContextMenu(Context.ClientPage.ClientRequest.Control, "right", (Control)contextMenu);
        }

        /* Custom access check for workflow */
        public static bool IsWorkflowUiCommandsEnabled(Item item)
        {
            return Context.User.IsAdministrator || item.Access.CanWriteLanguage() && (item.Locking.CanLock() || item.Locking.HasLock());
        }
    }
}
