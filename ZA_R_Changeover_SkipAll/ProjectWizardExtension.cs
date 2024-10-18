using System;
using Scada.AddIn.Contracts;

namespace ZA_R_Changeover_SkipAll
{
    /// <summary>
    /// Description of Project Wizard Extension.
    /// </summary>
    [AddInExtension("Changeover Skip All", "RT Addin Wizard for changeover Skip All")]
    public class ProjectWizardExtension : IProjectWizardExtension
    {
        #region IProjectWizardExtension implementation
        
        //Addin for the button Skip All in the overview page
        public void Run(IProject context, IBehavior behavior)
        {
            //Procedure ended -> Write COID
            //Read loaded procedure COID
            string sCOID_COProcedure = context.VariableCollection["CO_COID_ChangeoverProcedure"].GetValue(0).ToString();
            int COID_COProcedure = -1;
            Int32.TryParse(sCOID_COProcedure, out COID_COProcedure);
            //Save loaded procedure COID
            context.VariableCollection["CO_INOUT_COID_Actual"].SetValue(0, COID_COProcedure);

            //Reset aux var
            context.VariableCollection["CO_Steps_NumberStep"].SetValue(0, -1);
            context.VariableCollection["CO_StepsCompletedPerc"].SetValue(0, 100.0);
            //Menu
            context.VariableCollection["CO_Menu_General_Active[0]"].SetValue(0, 0);
            context.VariableCollection["CO_Menu_General_Active[1]"].SetValue(0, 0);
            context.VariableCollection["CO_Menu_General_Active[2]"].SetValue(0, 1);
            for (int li = 0; li < 5; li++)
            {
                //GP_Menu_Active
                context.VariableCollection[$"CO_Menu_Active[{li}]"].SetValue(0, 0);
                //GP_Menu_Description
                context.VariableCollection[$"CO_Menu_Description[{li}]"].SetValue(0, "");
                //GP_Menu_Done 
                context.VariableCollection[$"CO_Menu_Done[{li}]"].SetValue(0, 0);
                //GP_Menu_ElementVisible
                context.VariableCollection[$"CO_Menu_ElementVisible[{li}]"].SetValue(0, 0);
                //GP_Menu_LastElementVisible
                context.VariableCollection[$"CO_Menu_LastElementVisible[{li}]"].SetValue(0, 0);
                //GP_Menu_Number
                context.VariableCollection[$"CO_Menu_Number[{li}]"].SetValue(0, 0);

            }

            //Changeover completed -> Go to test page
            context.FunctionCollection["ss_Changeover_Test"].Execute();

        }

        #endregion
    }

}