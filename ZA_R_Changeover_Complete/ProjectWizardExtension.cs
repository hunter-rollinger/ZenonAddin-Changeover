using System;
using Scada.AddIn.Contracts;

using Scada.AddIn.Contracts.Variable;
using Scada.AddIn.Contracts.Function;


namespace ZA_R_Changeover_Complete
{
    /// <summary>
    /// Description of Project Wizard Extension.
    /// </summary>
    [AddInExtension("Changeover Complete", "RT Addin Wizard for changeover completed")]
    public class ProjectWizardExtension : IProjectWizardExtension
    {
        #region IProjectWizardExtension implementation

        //Addin wizard for PROCEDURE COMPLETE
        public void Run(IProject context, IBehavior behavior)
        {


            //Chek if the steps are done (GP_Steps_Done == 1)
            //CO_Steps_Done == 0 -> Not done / CO_Steps_Done == 2 Skip
            int _numSteps = int.Parse(context.VariableCollection["CO_Steps_NumberStep"].GetValue(0).ToString());
            bool _completed = true;
            for (int i = 0; i <= _numSteps; i++)
            {
                int done_step_i = int.Parse(context.VariableCollection[$"CO_Steps_Done[{i}]"].GetValue(0).ToString());
                if ((done_step_i == 0) || (done_step_i == 2))
                {
                    _completed = false;
                    break;
                }
            }
            //All the steps completed ?
            if (_completed)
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
                context.VariableCollection["CO_StepsCompletedPerc"].SetValue(0, 100.00);
                //Menu -> Activate Test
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

                //Changeover procedure completed -> Go to Test page
                context.FunctionCollection["ss_Changeover_Test"].Execute();

            }
            else
            {
                //Not all the steps are completed -> Set TRUE to Second execution
                //reset var aux then return to steps overview
                context.VariableCollection["CO_Steps_FirstExecution"].SetValue(0, 0);
                context.VariableCollection["CO_Steps_ActualStep"].SetValue(0, -1);
                //Menu -> Overview page
                context.VariableCollection["CO_Menu_General_Active[0]"].SetValue(0, 0);
                context.VariableCollection["CO_Menu_General_Active[1]"].SetValue(0, 1);
                context.VariableCollection["CO_Menu_General_Active[2]"].SetValue(0, 0);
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
                //Go to overview page
                context.FunctionCollection["ss_Changeover_Overview"].Execute();
            }



        }
        #endregion
    }

}