using System;
using Scada.AddIn.Contracts;

using Scada.AddIn.Contracts.Variable;

namespace ZA_R_Changeover_Resume
{
    /// <summary>
    /// Description of Project Wizard Extension.
    /// </summary>
    [AddInExtension("Changeover Resume", "RT Addin Wizard for changeover resume")]
    public class ProjectWizardExtension : IProjectWizardExtension
    {
        #region IProjectWizardExtension implementation
        //Addin wizard for the RESUME Logic -> Step in not done/Skip step
        //Only possible in second execution
        public void Run(IProject context, IBehavior behavior)
        {
            //CO_Steps_NumberStep -> Number of step in the procedure
            //CO_Steps_Done -> Data structure of the state of the step
            //Check the first step to be done
            //-1 = all steps done
            int _numSteps = int.Parse(context.VariableCollection["CO_Steps_NumberStep"].GetValue(0).ToString());
            int _firstStepToDo = -1;
            for (int i = 0; i <= _numSteps; i++)
            {
                int done_step_i = int.Parse(context.VariableCollection[$"CO_Steps_Done[{i}]"].GetValue(0).ToString());
                if ((done_step_i == 0) || (done_step_i == 2))
                {
                    _firstStepToDo = i;
                    break;
                }
            }
            //If all the steps are done -> Completed the second execution
            int _firstexecution_int = int.Parse(context.VariableCollection[$"CO_Steps_FirstExecution"].GetValue(0).ToString());
            bool _firstexecution = (_firstexecution_int == 1);
            //Impossible state -> For safety reason
            if (_firstexecution)
            {
                context.VariableCollection["CO_Steps_ActualStep"].SetValue(0, _firstStepToDo);
            }
            else
            {
                //Second execution
                //-1 : all steps done/otherwise number next step to be resumed
                //CO_Steps_ActualStep logic is in the Service
                if (_firstStepToDo == -1)
                {
                    //All steps done : numSteps+1 so the Service understand the all the steps are done and complete the procedure
                    //+1 : if the last step is skipped on first execution, on the second execution with resume GP_Steps_ActualStep cannot be change
                    //and the Service don't trigger the completed event
                    context.VariableCollection["CO_Steps_ActualStep"].SetValue(0, _numSteps + 1);
                }
                else
                {
                    context.VariableCollection["CO_Steps_ActualStep"].SetValue(0, _firstStepToDo);
                }
            }

        }
        #endregion
    }

}