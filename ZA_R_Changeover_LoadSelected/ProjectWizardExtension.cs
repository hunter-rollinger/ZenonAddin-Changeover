using System;
using Scada.AddIn.Contracts;

using Scada.AddIn.Contracts.Function;
using Scada.AddIn.Contracts.Variable;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;


namespace ZA_R_Changeover_LoadSelected
{
    /// <summary>
    /// Description of Project Wizard Extension.
    /// </summary>
    [AddInExtension("Changeover Load selected", "RT Addin Wizard for changeover load selected")]
    public class ProjectWizardExtension : IProjectWizardExtension
    {
        //Addin wizard to load the selected procedure from the json file


        //HMI language string code
        string GP_Language = String.Empty;
        //Requirements icon match
        private System.Collections.Generic.Dictionary<string, string> _RequirementsDictionary = null;

        #region IProjectWizardExtension implementation

        public void Run(IProject context, IBehavior behavior)
        {
            //Load HMI Language
            int _HMI_Language = 0;

            if (context.VariableCollection["Internal_Selected_Language"].IsOnline)
            {
                _HMI_Language = int.Parse(context.VariableCollection["Internal_Selected_Language"].GetValue(0).ToString());
            }
            switch (_HMI_Language)
            {
                case 0:
                    GP_Language = "it";
                    break;
                case 1:
                    GP_Language = "it";
                    break;
                case 2:
                    GP_Language = "en";
                    break;
                default:
                    GP_Language = "en";
                    break;
            }

            //Init requirements icon match from file
            _RequirementsDictionary = InitRequirementsIcon(context);
            if (_RequirementsDictionary == null)
            {
                return;
            }

            if (true)
            {
                //Load procedure selected
                //Rules : need to read Actual COID and Recipe Loaded COID
                //Check if co_IDACTUAL_to_IDDEST.json exists
                //If yes : load and start procedure
                //If not : go to Production page
                //Limit case
                //Se COID_ACTUAL == COID_DEST
                //File exist ?
                //If yes : load and start procedure
                //If not : go to Production page

                string sCOID_Actual = context.VariableCollection["CO_INOUT_COID_Actual"].GetValue(0).ToString();
                string sCOID_Destination = context.VariableCollection["[Recipes: Standard and RGM] RGM last selected recipe - comment 4 (local)"].GetValue(0).ToString();

                int COID_Actual = -1;
                int COID_Destination = -1;
                Int32.TryParse(sCOID_Actual, out COID_Actual);
                Int32.TryParse(sCOID_Destination, out COID_Destination);

                //if number not read -> go to production
                if((COID_Actual == -1) || (COID_Destination== -1))
                {
                    context.Parent.Parent.WriteLogEntry(Scada.AddIn.Contracts.Application.MessageLevel.Error, "CO LoadSelected error reading COID Number");
                    //Production request
                    context.VariableCollection["Internal_ReqPackML_Mode_Button"].SetValue(0, 1);
                    return;
                }

                //Save loaded procedure COID
                context.VariableCollection["CO_COID_ChangeoverProcedure"].SetValue(0, COID_Destination);

                string p_COID_Actual = string.Format("{0,3:D3}", COID_Actual);
                string p_COID_Destination = string.Format("{0,3:D3}", COID_Destination);

                string _fileName = $"co_{p_COID_Actual}_to_{p_COID_Destination}.json";

                string _completeFilePath = string.Empty;
                try
                {
                    //Load dir repository da file config
                    string _pathDirectoryConfigFile = Path.Combine(context.GetFolderPath(FolderPath.Others), "CO_Config_Directory_Json.txt");
                    string _pathDirectory = File.ReadAllText(_pathDirectoryConfigFile);

                    _completeFilePath = Path.Combine(_pathDirectory, _fileName);
                }
                catch (Exception)
                {
                    context.Parent.Parent.WriteLogEntry(Scada.AddIn.Contracts.Application.MessageLevel.Error, "CO LoadSelected error configuration or json file");
                }

                //If the file doesn't exist -> Go to production
                if(!File.Exists(_completeFilePath))
                {
                    context.VariableCollection["Internal_ReqPackML_Mode_Button"].SetValue(0, 1);
                    return;
                }

                //Load data from json
                if (_completeFilePath != String.Empty && File.Exists(_completeFilePath))
                {
                    JObject obj = null;
                    JArray _ja = null;
                    try
                    {
                        string _json = File.ReadAllText(_completeFilePath);
                        obj = JObject.Parse(_json);
                        //Media name before
                        string _media = (string)(string)obj["resizing"]["overview"]["media"]["before"].ToString();
                        int indexoflastslash = _media.LastIndexOf('/');
                        string _mediaName = _media.Substring(indexoflastslash + 1);
                        context.VariableCollection["CO_Overview_Media_Before"].SetValue(0, _mediaName);
                        //Media name after
                        _media = (string)(string)obj["resizing"]["overview"]["media"]["after"].ToString();
                        indexoflastslash = _media.LastIndexOf('/');
                        _mediaName = _media.Substring(indexoflastslash + 1);
                        context.VariableCollection["CO_Overview_Media_After"].SetValue(0, _mediaName);

                        //Overview help
                        context.VariableCollection["CO_Overview_Help"].SetValue(0, ReadKeyWordAndTranslate(obj, obj, "resizing", "overview", "help"));
                    }
                    catch (Exception)
                    {
                        context.Parent.Parent.WriteLogEntry(Scada.AddIn.Contracts.Application.MessageLevel.Error, "CO LoadSelected error reading json file");
                    }
                    if ((obj == null))
                    {
                        return;
                    }
                    //Load steps
                    try
                    {
                        _ja = JArray.Parse(obj["resizing"]["steps"].ToString());
                    }
                    catch (Exception)
                    {
                        context.Parent.Parent.WriteLogEntry(Scada.AddIn.Contracts.Application.MessageLevel.Error, "CO LoadSelected error reading json file");
                    }
                    if (_ja == null)
                    {
                        return;
                    }
                    for (int i = 0; i < _ja.Count; i++)
                    {
                        //Data structure in zenon is 100 fields
                        if(i>=100)
                        {
                            return;
                        }
                        //Step title   
                        context.VariableCollection["CO_Steps_Title[" + i.ToString() + "]"].SetValue(0, ReadKeyWordAndTranslate(obj, _ja[i], "description", "heading"));
                        //Step description
                        context.VariableCollection["CO_Steps_Description[" + i.ToString() + "]"].SetValue(0, ReadKeyWordAndTranslate(obj, _ja[i], "description", "minor"));
                        //Step isUnskippable
                        bool isunskippable = bool.Parse(ReadKeyWord(obj, _ja[i], "isUnskippable"));
                        context.VariableCollection["CO_Steps_IsUnskippable[" + i.ToString() + "]"].SetValue(0, isunskippable);
                        //Media name
                        string _media = (string)_ja[i]["media"][0].ToString();
                        int indexoflastslash = _media.LastIndexOf('/');
                        string _mediaName = _media.Substring(indexoflastslash + 1);
                        context.VariableCollection["CO_Steps_Media[" + i.ToString() + "]"].SetValue(0, _mediaName);
                        //Reset Steps done = 0/1==ok/2==skip
                        context.VariableCollection["CO_Steps_Done[" + i.ToString() + "]"].SetValue(0, 0);
                        //Requirements
                        JArray _jareqs = JArray.Parse(ReadKeyWord(obj, _ja[i], "requirements", "skills"));
                        if (_jareqs != null && _jareqs.Count > 0)
                        {
                            for (int rs = 0; rs < _jareqs.Count; rs++)
                            {
                                string rso = (string)_jareqs[rs];
                                string rqs = obj["translations"][GP_Language][rso].ToString();
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Skills[" + rs.ToString() + "]"].SetValue(0, rqs);
                                string rsindex = String.Empty;
                                if (_RequirementsDictionary.TryGetValue(rso, out rsindex))
                                {
                                    context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].SkillsIndex[" + rs.ToString() + "]"].SetValue(0, rsindex);
                                }
                                else
                                {
                                    context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].SkillsIndex[" + rs.ToString() + "]"].SetValue(0, 0);
                                }
                            }
                            for (int rs = _jareqs.Count; rs < 3; rs++)
                            {
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Skills[" + rs.ToString() + "]"].SetValue(0, "");
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].SkillsIndex[" + rs.ToString() + "]"].SetValue(0, 0);
                            }
                        }
                        else
                        {
                            for (int rs = 0; rs < 3; rs++)
                            {
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Skills[" + rs.ToString() + "]"].SetValue(0, "");
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].SkillsIndex[" + rs.ToString() + "]"].SetValue(0, 0);
                            }
                        }
                        JArray _jareqt = JArray.Parse(ReadKeyWord(obj, _ja[i], "requirements", "tools"));
                        if (_jareqt != null && _jareqt.Count > 0)
                        {
                            for (int rt = 0; rt < _jareqt.Count; rt++)
                            {
                                string rto = (string)_jareqt[rt];
                                string rqt = obj["translations"][GP_Language][rto].ToString();
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Tools[" + rt.ToString() + "]"].SetValue(0, rqt);
                                string rtindex = String.Empty;
                                if (_RequirementsDictionary.TryGetValue(rto, out rtindex))
                                {
                                    context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].ToolsIndex[" + rt.ToString() + "]"].SetValue(0, rtindex);
                                }
                                else
                                {
                                    context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].ToolsIndex[" + rt.ToString() + "]"].SetValue(0, 0);
                                }
                            }
                            for (int rt = _jareqs.Count; rt < 3; rt++)
                            {
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Tools[" + rt.ToString() + "]"].SetValue(0, "");
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].ToolsIndex[" + rt.ToString() + "]"].SetValue(0, 0);
                            }

                        }
                        else
                        {
                            for (int rt = 0; rt < 3; rt++)
                            {
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Tools[" + rt.ToString() + "]"].SetValue(0, "");
                                context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].ToolsIndex[" + rt.ToString() + "]"].SetValue(0, 0);
                            }
                        }

                    }
                    //Reset next step
                    for (int i = _ja.Count; i < 100; i++)
                    {
                        //Title
                        context.VariableCollection["CO_Steps_Title[" + i.ToString() + "]"].SetValue(0, "");
                        //Description
                        context.VariableCollection["CO_Steps_Description[" + i.ToString() + "]"].SetValue(0, "");
                        //IsUnskippable
                        context.VariableCollection["CO_Steps_IsUnskippable[" + i.ToString() + "]"].SetValue(0, 0);
                        //Media name
                        context.VariableCollection["CO_Steps_Media[" + i.ToString() + "]"].SetValue(0, "");
                        //Step done
                        context.VariableCollection["CO_Steps_Done[" + i.ToString() + "]"].SetValue(0, 0);
                        //Skills
                        for (int rs = 0; rs < 3; rs++)
                        {
                            context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Skills[" + rs.ToString() + "]"].SetValue(0, "");
                        }
                        //Tools
                        for (int rt = 0; rt < 3; rt++)
                        {
                            context.VariableCollection["CO_Steps_Requirements[" + i.ToString() + "].Tools[" + rt.ToString() + "]"].SetValue(0, "");
                        }
                    }

                    //Count-1 : 0 based
                    context.VariableCollection["CO_Steps_NumberStep"].SetValue(0, _ja.Count - 1);

                    //Test page description
                    JObject _joTest = JObject.Parse(obj["test"].ToString());
                    context.VariableCollection["CO_Test_Description"].SetValue(0, ReadKeyWordAndTranslate(obj,_joTest,"description"));
                
                    //Test steps description        
                    JArray _jareqts = JArray.Parse(_joTest["steps"].ToString());
                    if (_jareqts != null && _jareqts.Count > 0)
                    {
                        for(int i=0;i<_jareqts.Count;++i)
                        {
                            context.VariableCollection[$"CO_Test_Steps[{i.ToString()}]"].SetValue(0, ReadKeyWordAndTranslate(obj,_jareqts[i]));
                        }
                        context.VariableCollection["CO_Test_Steps_NumberSteps"].SetValue(0, _jareqts.Count - 1);
                        
                    }

                }
                //Reset var aux
                context.VariableCollection["CO_Steps_ActualStep"].SetValue(0, -1);
                context.VariableCollection["CO_StepsCompletedPerc"].SetValue(0, 0.00);
                context.VariableCollection["CO_Steps_FirstExecution"].SetValue(0, 1);
                //Menu
                context.VariableCollection["CO_Menu_General_Active[0]"].SetValue(0, 0);
                context.VariableCollection["CO_Menu_General_Active[1]"].SetValue(0, 1);
                context.VariableCollection["CO_Menu_General_Active[2]"].SetValue(0, 0);

                //Change page to Steps Overview
                context.FunctionCollection["ss_Changeover_Overview"].Execute();
            }
        }

        //Load Requirements match from file : KEYNAME=Icon index
        private System.Collections.Generic.Dictionary<string, string> InitRequirementsIcon(IProject context)
        {
            string othersdirectory = context.GetFolderPath(FolderPath.Others);
            string[] _requirements = null;
            try
            {
                string _pathDirectoryConfigFile = Path.Combine(othersdirectory, "GP_Config_Requirements.txt");
                _requirements = File.ReadAllLines(_pathDirectoryConfigFile);
            }
            catch (Exception)
            {
                context.Parent.Parent.WriteLogEntry(Scada.AddIn.Contracts.Application.MessageLevel.Error, "CO-GP LoadSelected error requirements file");
            }
            if (_requirements == null)
            {
                return null;
            }

            System.Collections.Generic.Dictionary<string, string> _reqdic = new System.Collections.Generic.Dictionary<string, string>();

            foreach (string line in _requirements)
            {
                string[] req = line.Split('=');
                if (req.Length == 2)
                {
                    _reqdic.Add(req[0], req[1]);
                }
            }

            return _reqdic;
        }
        #endregion

        private string ReadKeyWordAndTranslate(JObject obj, JToken token, string parameter1="", string parameter2 = "", string parameter3="")
        {
            //Example
            //obj["translations"][GP_Language][(string)_ja[i]["description"]["heading"]].ToString()

            JToken _keyword = null;
            if (parameter3 != "")
            {
                _keyword = token[parameter1][parameter2][parameter3];
                if (_keyword == null)
                {
                    return String.Empty;
                }
            }else if(parameter2 != "")
            {
                _keyword = token[parameter1][parameter2];
                if (_keyword == null)
                {
                    return String.Empty;
                }
            }
            else if(parameter1 != "")
            {
                _keyword = token[parameter1];
                if (_keyword == null)
                {
                    return String.Empty;
                }
            }else
            {
                _keyword = token;
                if (_keyword == null)
                {
                    return String.Empty;
                }

            }

            JToken _keywordtranslated = obj["translations"][GP_Language][(string)_keyword];
            if (_keywordtranslated == null)
            {
                return _keyword.ToString();
            }

            return _keywordtranslated.ToString();

        }

        private string ReadKeyWord(JObject obj, JToken token, string parameter1, string parameter2 = "")
        {
            //Example
            //_ja[i]["isUnskippable"]
            //_ja[i]["requirements"]["tools"]
            JToken _keyword = null;
            if (parameter2 != "")
            {
                _keyword = token[parameter1][parameter2];
                if (_keyword == null)
                {
                    return String.Empty;
                }

            }
            else
            {
                _keyword = token[parameter1];
                if (_keyword == null)
                {
                    return String.Empty;
                }
            }
            return _keyword.ToString();

        }


    }

}