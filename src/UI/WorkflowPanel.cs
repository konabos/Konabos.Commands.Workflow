using Sitecore.Data.Items;
using Sitecore.Diagnostics;
using Sitecore.Globalization;
using Sitecore.Security.AccessControl;
using Sitecore.Security.Accounts;
using Sitecore.Shell.Framework.CommandBuilders;
using Sitecore.Shell.Framework.Commands;
using Sitecore.Shell.Web.UI.WebControls;
using Sitecore.Web.UI.WebControls.Ribbons;
using Sitecore.Workflows;
using System.Web.UI;
using Sitecore;

namespace Konabos.Commands.Workflow.UI
{
    /*
     * This class is copy/pasted from Sitecore workflow panel, only Flag4 on line 52 has been modified.
     */
    public class WorkflowPanel : RibbonPanel
    {
        /// <summary>The _check in item.</summary>
        private Item checkInItem;

        /// <summary>Renders the panel.</summary>
        /// <param name="output">The output.</param>
        /// <param name="ribbon">The ribbon.</param>
        /// <param name="button">The button.</param>
        /// <param name="context">The context.</param>
        public override void Render(
          HtmlTextWriter output,
          Ribbon ribbon,
          Item button,
          CommandContext context)
        {
            Assert.ArgumentNotNull((object)output, nameof(output));
            Assert.ArgumentNotNull((object)ribbon, nameof(ribbon));
            Assert.ArgumentNotNull((object)button, nameof(button));
            Assert.ArgumentNotNull((object)context, nameof(context));
            if (context.Items.Length < 1)
                return;
            Item obj = context.Items[0];
            if (!this.HasField(obj, FieldIDs.Workflow) || !Sitecore.Configuration.Settings.Workflows.Enabled)
                return;
            IWorkflow workflow;
            WorkflowCommand[] commands;
            WorkflowPanel.GetCommands(context.Items, out workflow, out commands);
            bool flag1 = this.IsCommandEnabled("item:checkout", obj);
            bool flag2 = WorkflowPanel.CanShowCommands(obj, commands);
            bool flag3 = this.IsCommandEnabled("item:checkin", obj);
            //bool flag4 = Context.User.IsAdministrator || obj.Locking.HasLock() || !Sitecore.Configuration.Settings.RequireLockBeforeEditing;
            /* Override: Use same logic/permission to enable the command as allowing showing to user */
            bool flag4 = flag2;
            this.RenderText(output, WorkflowPanel.GetText(context.Items));
            if (!(workflow != null | flag1 | flag2 | flag3))
                return;
            Context.ClientPage.ClientResponse.DisableOutput();
            ribbon.BeginSmallButtons(output);
            if (flag1)
                this.RenderSmallButton(output, ribbon, string.Empty, Translate.Text("Edit"), "Office/24x24/edit_in_workflow.png", Translate.Text("Start editing this item."), "item:checkout", this.Enabled, false);
            if (flag3)
            {
                Item checkInItem = this.GetCheckInItem();
                if (checkInItem != null)
                    this.RenderSmallButton(output, ribbon, string.Empty, checkInItem["Header"], checkInItem["Icon"], Translate.Text("Check this item in."), "item:checkin", this.Enabled, false);
            }
            if (workflow != null)
                this.RenderSmallButton(output, ribbon, Sitecore.Web.UI.HtmlControls.Control.GetUniqueID("B"), Translate.Text("History"), "Office/16x16/history.png", Translate.Text("Show the workflow history."), "item:workflowhistory", this.Enabled, false);
            if (flag2)
            {
                foreach (WorkflowCommand command in commands)
                    this.RenderSmallButton(output, ribbon, string.Empty, command.DisplayName, command.Icon, command.DisplayName, new WorkflowCommandBuilder(obj, workflow, command).ToString(), this.Enabled & flag4, false);
            }
            ribbon.EndSmallButtons(output);
            Context.ClientPage.ClientResponse.EnableOutput();
        }

        /// <summary>Determines whether this instance can show commands.</summary>
        /// <param name="item">The item to check.</param>
        /// <param name="commands">The commands.</param>
        /// <returns>
        /// <c>true</c> if this instance [can show commands] the specified item; otherwise, <c>false</c>.
        /// </returns>
        public static bool CanShowCommands(Item item, WorkflowCommand[] commands)
        {
            Assert.ArgumentNotNull((object)item, nameof(item));
            return !item.Appearance.ReadOnly && commands != null && commands.Length != 0 && (Context.IsAdministrator || item.Access.CanWriteLanguage() && (item.Locking.CanLock() || item.Locking.HasLock()));
        }

        /// <summary>Gets the commands.</summary>
        /// <param name="items">The items to get commands for.</param>
        /// <param name="workflow">The workflow.</param>
        /// <param name="commands">The commands.</param>
        private static void GetCommands(
          Item[] items,
          out IWorkflow workflow,
          out WorkflowCommand[] commands)
        {
            Assert.ArgumentNotNull((object)items, nameof(items));
            Item obj = items[0];
            if (obj != null)
            {
                IWorkflowProvider workflowProvider = Context.ContentDatabase.WorkflowProvider;
                if (workflowProvider != null && workflowProvider.GetWorkflows().Length != 0)
                {
                    workflow = workflowProvider.GetWorkflow(obj);
                    if (workflow != null && workflow.GetState(obj) != null)
                    {
                        commands = WorkflowFilterer.FilterVisibleCommands(workflow.GetCommands(obj), obj);
                        return;
                    }
                }
            }
            workflow = (IWorkflow)null;
            commands = (WorkflowCommand[])null;
        }

        /// <summary>Gets the text.</summary>
        /// <param name="items">The items.</param>
        /// <returns>The get text.</returns>
        private static string GetText(Item[] items)
        {
            Assert.ArgumentNotNull((object)items, nameof(items));
            if (items.Length == 0 || items.Length != 1)
                return string.Empty;
            Item entity = items[0];
            if (entity.Appearance.ReadOnly)
                return string.Empty;
            if (AuthorizationManager.IsAllowed((ISecurable)entity, AccessRight.ItemWrite, (Account)Context.User))
            {
                if (entity.Locking.HasLock())
                    return Translate.Text("<b>You</b> have locked this item.");
                if (entity.Locking.IsLocked())
                    return Translate.Text("<b>\"{0}\"</b> has locked this item.", (object)StringUtil.GetString(entity.Locking.GetOwnerWithoutDomain(), "?"));
                if (entity.Locking.CanLock())
                    return Translate.Text("Click Edit to lock and edit this item.");
                IWorkflow workflow = entity.State.GetWorkflow();
                WorkflowState workflowState = entity.State.GetWorkflowState();
                if (workflow == null || workflowState == null)
                    return Translate.Text("You do not have permission to<br/>edit the content of this item.");
                if (workflowState.FinalState)
                    return Translate.Text("This item has been approved.");
                return Translate.Text("The item is in the <b>{0}</b> state<br/>in the <b>{1}</b> workflow.", (object)StringUtil.GetString(workflowState.DisplayName, "?"), (object)StringUtil.GetString(workflow.Appearance.DisplayName, "?"));
            }
            if (entity.Access.CanWrite())
                return Translate.Text("Click Edit to lock and edit this item.");
            IWorkflow workflow1 = entity.State.GetWorkflow();
            WorkflowState workflowState1 = entity.State.GetWorkflowState();
            if (workflow1 == null || workflowState1 == null)
                return Translate.Text("You do not have permission to<br/>edit the content of this item.");
            if (workflowState1.FinalState)
                return Translate.Text("This item has been approved.");
            return Translate.Text("The item is in the <b>{0}</b> state<br/>in the <b>{1}</b> workflow.", (object)StringUtil.GetString(workflowState1.DisplayName, "?"), (object)StringUtil.GetString(workflow1.Appearance.DisplayName, "?"));
        }

        /// <summary>Gets the check in item.</summary>
        /// <returns>Check in workflow item</returns>
        private Item GetCheckInItem()
        {
            if (this.checkInItem == null)
                this.checkInItem = Context.Database.Items["/sitecore/system/Settings/Workflow/Check In"];
            return this.checkInItem;
        }

        /// <summary>
        /// Determines whether command enabled for the specified item.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="item">The item to check.</param>
        /// <returns>
        /// 	<c>true</c> if [is command enabled] [the specified command]; otherwise, <c>false</c>.
        /// </returns>
        private bool IsCommandEnabled(string command, Item item)
        {
            Assert.ArgumentNotNullOrEmpty(command, nameof(command));
            Assert.ArgumentNotNull((object)item, nameof(item));
            CommandState commandState = CommandManager.QueryState(command, item);
            return commandState == CommandState.Down || commandState == CommandState.Enabled;
        }
    }
}
