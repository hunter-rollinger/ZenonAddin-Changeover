using System;
using Scada.AddIn.Contracts;

using Scada.AddIn.Contracts.Variable;
using Scada.AddIn.Contracts.Function;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;


namespace ZA_R_Changeover_Service
{
    /// <summary>
    /// Description of Project Service Extension.
    /// </summary>
    [AddInExtension("Changeover Service", "RT Addin Service for changeover", DefaultStartMode =DefaultStartupModes.Auto)]
    public class ProjectServiceExtension : IProjectServiceExtension
    {
        //Service for changeover procedure

        IProject _prj = null;
        //Event for variable change
        IOnlineVariableContainer _olvStep = null;
        //Function to execute
        IFunction _ss_Changeover_StepPage = null;
        IFunction _ss_Changeover_Complete = null;
        IFunction _ss_Changeover_Resume = null;

        string _pathDirectoryConfigFile = String.Empty;


        #region IProjectServiceExtension implementation

        public void Start(IProject context, IBehavior behavior)
        {
            _prj = context;

            //Initialize img directory
            bool okimg = InitializeImgDirectory();

            //Next steps logic
            _prj.OnlineVariableContainerCollection.Delete("CO_Steps");
            _olvStep = _prj.OnlineVariableContainerCollection.Create("CO_Steps");
            _olvStep.AddVariable("CO_Steps_ActualStep");
            _olvStep.Changed += _olvStep_Changed;
            _olvStep.Activate();

            //Function to execute
            _ss_Changeover_StepPage = _prj.FunctionCollection["ss_Changeover_Step"];
            _ss_Changeover_Complete = _prj.FunctionCollection["Addin_Changeover_Complete"];
            _ss_Changeover_Resume = _prj.FunctionCollection["Addin_Changeover_Resume"];


        }

        public void Stop()
        {
            //deactivate events for zenon reload and memory leak
            if (_olvStep != null)
            {
                _olvStep.Deactivate();
                _olvStep.Changed -= _olvStep_Changed;
                _olvStep = null;
            }

            _ss_Changeover_StepPage = null;
            _ss_Changeover_Complete = null;
            _ss_Changeover_Resume = null;
        }

        #endregion

        //Initialize reference for images directory
        private bool InitializeImgDirectory()
        {
            bool _error = false;
            string _pathDirectory = String.Empty;

            try
            {
                _pathDirectoryConfigFile = Path.Combine(_prj.GetFolderPath(FolderPath.Others), "CO_Config_Directory_Images.txt");

                //Get complete path 

                if (File.Exists(_pathDirectoryConfigFile))
                {
                    _pathDirectory = File.ReadAllText(_pathDirectoryConfigFile);
                    _prj.VariableCollection["CO_DirectoryPath_Media"].SetValue(0, _pathDirectory);
                }
                else
                {
                    _error = true;
                }

            }
            catch (Exception)
            {
                _prj.Parent.Parent.WriteLogEntry(Scada.AddIn.Contracts.Application.MessageLevel.Error, "CO Service error configuration or json file - InitializeImgDirectory");
                _error = true;
            }
            return _error;
        }

        //Logic for steps page navigation
        //GP_Steps_ActualStep can be setted by HMI and by Addin Resume 
        private void _olvStep_Changed(object sender, ChangedEventArgs e)
        {
            int _varvalue = int.Parse(e.Variable.GetValue(0).ToString());
            switch (e.Variable.Name)
            {
                case "CO_Steps_ActualStep":
                    if (_varvalue > -1)
                    {
                        int _numSteps = int.Parse(_prj.VariableCollection["CO_Steps_NumberStep"].GetValue(0).ToString());

                        //Menu logic
                        //_varvalue = Actual step
                        int first_step = -1;
                        int last_step = -1;
                        int _menu_index = 0;
                        if (_varvalue < 3)
                        {
                            first_step = 0;
                            last_step = 3;
                            _menu_index = 0;
                        }
                        else
                        {
                            first_step = _varvalue - 2;
                            last_step = _varvalue + 1;
                            if (last_step > _numSteps)
                            {
                                first_step = _varvalue - 3;
                                last_step = _varvalue;
                            }
                            _menu_index = 0;

                        }
                        for (int i = first_step; i <= last_step; i++)
                        {
                            _prj.VariableCollection[$"CO_Menu_Number[{_menu_index}]"].SetValue(0, i);
                            _prj.VariableCollection[$"CO_Menu_Done[{_menu_index}]"].SetValue(0, _prj.VariableCollection[$"CO_Steps_Done[{i}]"].GetValue(0));
                            if (i <= 9)
                            {
                                _prj.VariableCollection[$"CO_Menu_Description[{_menu_index}]"].SetValue(0, $"0{i}");
                            }
                            else
                            {
                                _prj.VariableCollection[$"CO_Menu_Description[{_menu_index}]"].SetValue(0, $"{i}");
                            }
                            if (_varvalue == i)
                            {
                                _prj.VariableCollection[$"CO_Menu_Active[{_menu_index}]"].SetValue(0, 1);
                            }
                            else
                            {
                                _prj.VariableCollection[$"CO_Menu_Active[{_menu_index}]"].SetValue(0, 0);
                            }
                            if (i <= _numSteps)
                            {
                                _prj.VariableCollection[$"CO_Menu_ElementVisible[{_menu_index}]"].SetValue(0, 1);
                            }
                            else
                            {
                                _prj.VariableCollection[$"CO_Menu_ElementVisible[{_menu_index}]"].SetValue(0, 0);
                            }
                            if (_numSteps > 3 && last_step <= (_numSteps - 1))
                            {
                                _prj.VariableCollection[$"CO_Menu_ElementVisible[4]"].SetValue(0, 1);
                            }
                            else
                            {
                                _prj.VariableCollection[$"CO_Menu_ElementVisible[4]"].SetValue(0, 0);
                            }
                            if (i == _numSteps)
                            {
                                _prj.VariableCollection[$"CO_Menu_LastElementVisible[{_menu_index}]"].SetValue(0, 1);
                            }
                            else
                            {
                                _prj.VariableCollection[$"CO_Menu_LastElementVisible[{_menu_index}]"].SetValue(0, 0);
                            }


                            _menu_index++;
                        }

                        //CO_Steps_NumberStep
                        //NumStep = 0 based -> Steps from 00 to <= NumStep
                        //CO_Steps_Done
                        //Calculate steps done (Done==1) and HMI %

                        int _numStepsCompleted = 0;
                        for (int i = 0; i <= _numSteps; i++)
                        {
                            int done_step_i = int.Parse(_prj.VariableCollection[$"CO_Steps_Done[{i}]"].GetValue(0).ToString());
                            if (done_step_i == 1)
                            {
                                _numStepsCompleted++;
                            }
                        }
                        //zenon variable HMI with 1 decimal point
                        double _numStepsCompletedPercent = ((double)_numStepsCompleted / (double)(_numSteps + 1)) * 100.0;
                        _prj.VariableCollection["CO_StepsCompletedPerc"].SetValue(0, _numStepsCompletedPercent);

                        //Navigation Logic
                        //First execution : Back/Skip/Complete button
                        //Second execution : Back/Resume/Complete button
                        int _firstexecution_int = int.Parse(_prj.VariableCollection[$"CO_Steps_FirstExecution"].GetValue(0).ToString());
                        bool _firstexecution = (_firstexecution_int == 1);
                        //First execution : Back/Skip/Complete
                        if (_firstexecution)
                        {
                            //First execution
                            //last step : if the Actual Step value is > Number of Steps -> Invoke the Addin Wizard COMPLETE
                            //otherwise button Back/Skip/Complete on page made +1/-1 GP_Steps_ActualStep -> Visualize new page
                            if (_varvalue > _numSteps)
                            {
                                _ss_Changeover_Complete.Execute();
                            }
                            else
                            {
                                _ss_Changeover_StepPage.Execute();
                            }
                        }
                        else
                        {
                            //Second execution : Button Back/Next/Complete
                            //Button complete need to execute Addin Wizard RESUME : check if all steps completed or next step in Skip/Not done state
                            if (_numStepsCompleted > _numSteps)
                            {
                                _ss_Changeover_Complete.Execute();
                            }
                            else
                            {
                                _ss_Changeover_StepPage.Execute();
                            }

                        }


                    }
                    break;
                default:
                    break;

            }
        }

    }
}