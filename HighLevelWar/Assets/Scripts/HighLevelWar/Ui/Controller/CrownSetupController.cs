using System;
using BbxCommon;
using BbxCommon.Ui;
using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;
namespace HighLevelWar
{
    public sealed class CrownSetupController : CrownUiControllerBase<CrownSetupView>
    {
        private static readonly ProfilerMarker RefreshMarker=new("CrownSetup.Refresh");
        private static readonly ProfilerMarker SelectMapMarker=new("CrownSetup.SelectMap");
        private CrownFrontEndComponent m_Front;
        private ListenableItemListener m_Changed;
        private string m_Notice;
        private CrownSetupMapPreview preview;
        private CrownMapDefinition previewMap;
        private readonly List<CrownMapDefinition> m_Maps=new();
        private readonly List<UiChoiceOption> m_Choices=new();
        private readonly List<CrownAiRoleData> m_Roles=new();
        protected override void InitListeners()=>m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownInit()
        {
            m_View.Back.onClick.AddListener(Hide);m_View.Start.onClick.AddListener(StartBattle);
        }
        protected override void OnCrownShow()
        {
            m_View.First.Requested=button=>OpenRule(0,button);m_View.Fog.Requested=button=>OpenRule(1,button);
            m_Notice=null;
            transform.SetAsLastSibling();m_Front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();if(m_Front==null)return;
            m_Changed.RebindTarget(m_Front.SetupChanged);m_Maps.Clear();
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            foreach(var map in catalog.AllMaps)
                m_Maps.Add(map);
            var setup=m_Front.Setup;CrownSetupRules.NormalizeInput(setup);
            var selected=m_Maps.Find(x=>x.Id==setup.MapId);
            if(selected==null)
            {
                selected=m_Maps.Find(x=>x.MaxPlayers>=2 && x.MaxPlayers<=8)??(m_Maps.Count>0?m_Maps[0]:null);
                setup.MapId=selected?.Id;
            }
            if(selected!=null && selected.MaxPlayers>=2 && selected.MaxPlayers<=8 && setup.Players.Length!=selected.MaxPlayers)CrownSetupRules.ChangeMap(setup,selected);
            Refresh();
            if(setup.Players.Length>0)m_View.Players.GetItem<CrownSetupPlayerRowController>(0).FocusControl();
        }
        private void Changed(string notice=null){m_Notice=notice;m_Front.LoadError=null;m_Front.SetupChanged.SetValue(m_Front.SetupChanged.Value+1);}
        public bool CancelChoice()=>m_View.Popup.Cancel();
        private void Refresh()
        {
            using var sample=RefreshMarker.Auto();
            if(m_Front==null)return;var setup=m_Front.Setup;var map=m_Maps.Find(x=>x.Id==setup.MapId);
            m_View.Popup.ClearButtons();
            m_View.Players.ModifyCount<CrownSetupPlayerRowController>(setup.Players.Length);
            m_View.PlayerScroll.content.sizeDelta=new Vector2(0,setup.Players.Length*56-8);
            for(int i=0;i<setup.Players.Length;i++)m_View.Players.GetItem<CrownSetupPlayerRowController>(i).Bind(i,setup.Players[i],m_View.PlayerScroll.viewport,m_View.Popup,OpenPlayer,ChangeResourceLevel);
            m_View.Popup.Register(m_View.First);m_View.Popup.Register(m_View.Fog);
            m_View.First.Set(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(setup.FirstPlayer+1),null,Color.clear);m_View.Fog.Set(setup.Fog?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0749"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0750"),null,Color.clear);
            m_View.Maps.ModifyCount<CrownSetupMapRowController>(m_Maps.Count);m_View.MapScroll.content.sizeDelta=new Vector2(0,Mathf.Max(0,m_Maps.Count*50-6));
            for(int i=0;i<m_Maps.Count;i++)m_View.Maps.GetItem<CrownSetupMapRowController>(i).Bind(m_Maps[i],i,map==m_Maps[i],m_Maps[i].MaxPlayers>=2 && m_Maps[i].MaxPlayers<=8,SelectMap);
            m_View.EmptyMaps.text=m_Maps.Count==0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0751"):"";
            var problems=CrownSetupRules.StructureProblems(setup,validateRoleContent:false);
            if(map==null)problems.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0335"));
            else
            {
                if(setup.Players.Length!=map.MaxPlayers)problems.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0336"));
            }
            for(int i=0;i<setup.Players.Length;i++)
            {
                string prefix=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(i+1)+"：";m_View.Players.GetItem<CrownSetupPlayerRowController>(i).SetError(problems.Exists(p=>p.StartsWith(prefix,StringComparison.Ordinal)));
            }
            m_View.Start.interactable=problems.Count==0 && !m_Front.Loading;
            if(problems.Count==0 && string.IsNullOrEmpty(m_Front.LoadError))
                problems.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0753"));
            if(!string.IsNullOrEmpty(m_Front.LoadError))problems.Insert(0,m_Front.LoadError);
            if(!string.IsNullOrEmpty(m_Notice))problems.Insert(0,m_Notice);
            m_View.Error.text=string.Join("\n",problems);
            float errorHeight=Mathf.Max(m_View.ErrorScroll.viewport.rect.height,m_View.Error.GetPreferredValues(m_View.Error.text,1100,0).y+8);
            m_View.ErrorScroll.content.sizeDelta=new Vector2(0,errorHeight);m_View.Error.rectTransform.sizeDelta=new Vector2(1100,errorHeight);m_View.Error.rectTransform.anchoredPosition=new Vector2(0,-errorHeight*.5f);
            m_View.Details.text=MapDetails(map);
            float detailsHeight=Mathf.Max(m_View.DetailScroll.viewport.rect.height,m_View.Details.GetPreferredValues(m_View.Details.text,580,0).y+12);
            m_View.DetailScroll.content.sizeDelta=new Vector2(0,detailsHeight);m_View.Details.rectTransform.sizeDelta=new Vector2(580,detailsHeight);
            m_View.Details.rectTransform.anchoredPosition=new Vector2(0,-detailsHeight*.5f);m_View.DetailScroll.verticalNormalizedPosition=1;
            if(map!=previewMap)
            {
                m_View.Preview.sprite=null;previewMap=map;
                if(map!=null)try
                {
                    preview??=new CrownSetupMapPreview();
                    m_View.Preview.sprite=preview.Render(map);
                }
                catch(Exception error){Debug.LogException(error);}
            }
            m_View.Preview.enabled=m_View.Preview.sprite!=null;
            m_View.PreviewStatus.text=map==null?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0756"):m_View.Preview.sprite==null?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0757"):"";
            RefreshSpawns(map,setup);
        }
        private void RefreshSpawns(CrownMapDefinition map,CrownBattleStageStartupData setup)
        {
            var sprite=m_View.Preview.sprite;var box=m_View.Preview.rectTransform.rect;float width=box.width,height=box.height;
            if(sprite!=null){float ratio=sprite.rect.width/sprite.rect.height;if(width/height>ratio)width=height*ratio;else height=width/ratio;}
            for(int i=0;i<m_View.SpawnRoots.Length;i++)
            {
                var spawn=map==null?null:CrownSetupRules.Spawn(map,i);bool visible=sprite!=null && spawn!=null && i<setup.Players.Length;
                m_View.SpawnPortraits[i].sprite=null;m_View.SpawnPortraits[i].enabled=false;
                m_View.SpawnRoots[i].gameObject.SetActive(visible);if(!visible)continue;
                var player=setup.Players[i];m_View.SpawnRoots[i].anchoredPosition=new Vector2(((spawn.Centroid.x+.5f)/map.Width-.5f)*width+12,(.5f-(spawn.Centroid.y+.5f)/map.Height)*height+12);
                m_View.SpawnColors[i].color=player.Enabled?CrownPlayerColors.Color(player.ColorRgb):new Color(.3f,.32f,.34f);
                string portraitKey=player.Control==CrownPlayerControl.Local?CrownPreferences.Current.PlayerPortraitKey:
                    player.Control==CrownPlayerControl.RoleAi?CrownSetupRules.Role(player.RoleId)?.PortraitKey:null;
                var portrait=string.IsNullOrWhiteSpace(portraitKey)?null:ResourceApi.LoadSprite(portraitKey);
                m_View.SpawnPortraits[i].sprite=portrait;m_View.SpawnPortraits[i].enabled=portrait!=null;
                m_View.SpawnNumbers[i].gameObject.SetActive(portrait==null);
                m_View.SpawnNumbers[i].text=(i+1).ToString();m_View.SpawnTeams[i].text=player.Enabled?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(i+1):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0759");
            }
        }
        private static string MapDetails(CrownMapDefinition map)
        {
            if(map==null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0320");
            return BbxCommon.LocApi.GetLocText("CROWN_SETUP_MAP_INFO",BbxCommon.LocApi.GetLocText(map.Name),map.Width,map.Height,map.MaxPlayers)
                +(map.IsCustom?(string.IsNullOrWhiteSpace(map.Description)?"":"\n"+map.Description):(string.IsNullOrWhiteSpace(map.DescriptionKey)?"":"\n"+BbxCommon.LocApi.GetLocText(map.DescriptionKey)));
        }
        private void SelectMap(string id)
        {
            using var sample=SelectMapMarker.Auto();
            m_View.Popup.Cancel(false);var map=m_Maps.Find(x=>x.Id==id);if(map==null || id==m_Front.Setup.MapId)return;
            if(map.MaxPlayers<2 || map.MaxPlayers>8){m_Front.Setup.MapId=id;Changed();return;}
            var removed=CrownSetupRules.RemovedEnabledPlayers(m_Front.Setup,map);
            if(removed.Count==0){Changed(CrownSetupRules.ChangeMap(m_Front.Setup,map));return;}
            var original=m_Front.Setup;
            UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0760")+BbxCommon.LocApi.GetLocText(map.Name)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0761")+string.Join("、",removed.ConvertAll(i=>(i+1).ToString()))+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0762"),()=>
            {
                if(!IsShown() || m_Front?.Setup!=original)return;
                Changed(CrownSetupRules.ChangeMap(original,map));
            });
        }
        private static string Stars(int rating) => new string('★',rating)+new string('☆',5-rating);

        private void ChangeResourceLevel(int slot,int delta)
        {
            var row=CrownSetupRules.Row(m_Front.Setup,slot);
            if(row.Control!=CrownPlayerControl.RoleAi)return;
            row.AiResourceLevel=Mathf.Clamp(row.AiResourceLevel+delta,0,CrownSetupRules.MaxAiResourceLevel);
            Changed();
        }

        private void OpenPlayer(int slot,int column,UiChoiceButton button)
        {
            var setup=m_Front.Setup;var row=CrownSetupRules.Row(setup,slot);m_Choices.Clear();int selected=0;
            if(column==1 && row.Control==CrownPlayerControl.RoleAi)return;
            if(column==0)
            {
                m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0763")));
                m_Roles.Clear();m_Roles.AddRange(CrownSetupRules.SelectableRoles());
                foreach(var role in m_Roles)
                {
                    string problem=CrownSetupRules.RoleProblem(role.Id,validateContent:false);
                    var portrait=string.IsNullOrEmpty(role.PortraitKey)?null:ResourceApi.LoadSprite(role.PortraitKey);
                    m_Choices.Add(new UiChoiceOption(role.DisplayName)
                    {
                        Icon=portrait,Color=portrait==null?Color.black:Color.white,IconSize=new Vector2(36,36),
                        Enabled=problem==null,Reason=problem==null?null:BbxCommon.LocApi.GetLocText("CROWN_TEXT_0766"),
                        PreviewTitle=role.DisplayName,
                        Description=problem??(CrownFactionCsvData.Get(role.Faction).DisplayName+"    "+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0768")+Stars(role.DifficultyStars)+"\n"+role.Biography+"\n"+BbxCommon.LocApi.GetLocText("CROWN_SETUP_ROLE_ROSTER",role.RosterText))
                    });
                }
                m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0750")));
                int roleIndex=m_Roles.FindIndex(role=>role.Id==row.RoleId);
                selected=row.Control==CrownPlayerControl.Local?0:row.Control==CrownPlayerControl.Closed?m_Roles.Count+1:roleIndex<0?-1:roleIndex+1;
            }
            var factions=(CrownFaction[])Enum.GetValues(typeof(CrownFaction));
            if(column==1)
            {
                foreach(var faction in factions)
                {
                    var data=CrownFactionCsvData.Get(faction);
                    var description=string.IsNullOrEmpty(data.DescriptionKey)?null:BbxCommon.LocApi.GetLocText(data.DescriptionKey);
                    if(description!=null && data.DifficultyStars>0)
                        description=BbxCommon.LocApi.GetLocText("CROWN_FACTION_DIFFICULTY",Stars(data.DifficultyStars))+"\n"+description;
                    m_Choices.Add(new UiChoiceOption(data.DisplayName)
                    {
                        Icon=ResourceApi.LoadSprite(data.EmblemKey),Color=Color.white,
                        PreviewTitle="<b>"+data.DisplayName+"</b>",Description=description
                    });
                }
                selected=Array.IndexOf(factions,row.Faction);
            }
            if(column==2)
            {
                foreach(int rgb in CrownPlayerColors.Presets)m_Choices.Add(new UiChoiceOption(null){Color=CrownPlayerColors.Color(rgb),IconSize=button.Icon.rectTransform.sizeDelta});
                selected=Array.IndexOf(CrownPlayerColors.Presets,row.ColorRgb);
            }
            if(column==3){for(int i=1;i<=8;i++)m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0774")+i));selected=row.Team-1;}
            m_View.Popup.Open(button,m_Choices,selected,index=>
            {
                string notice=null;if(column==0)notice=index==0 || index==m_Roles.Count+1?CrownSetupRules.SetControl(setup,slot,index==0?CrownPlayerControl.Local:CrownPlayerControl.Closed):CrownSetupRules.SetRole(setup,slot,m_Roles[index-1].Id,validateContent:false);
                else if(column==1)CrownSetupRules.SetFaction(setup,slot,factions[index]);
                else if(column==2)CrownSetupRules.SetColor(setup,slot,CrownPlayerColors.Presets[index]);else row.Team=index+1;
                Changed(notice);
            });
        }
        private void OpenRule(int rule,UiChoiceButton button)
        {
            var setup=m_Front.Setup;m_Choices.Clear();int selected=0;var values=new List<int>();
            if(rule==0){for(int i=0;i<setup.Players.Length;i++)if(setup.Players[i].Enabled){values.Add(i);m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(i+1)));}selected=values.IndexOf(setup.FirstPlayer);}
            else {values.Add(0);values.Add(1);m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0750")));m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0749")));selected=setup.Fog?1:0;}
            m_View.Popup.Open(button,m_Choices,selected,index=>{if(rule==0)setup.FirstPlayer=values[index];else setup.Fog=values[index]==1;Changed();});
        }
        private void StartBattle()
        {
            if(m_Front==null || m_Front.Loading || !m_View.Start.interactable)return;
            try
            {
                var input=m_Front.Setup.CreateSnapshot();
                var errors=CrownSetupRules.Problems(input,DataApi.GetData<CrownMapCatalogData>().Find(input.MapId));if(errors.Count>0)throw new ArgumentException(string.Join("\n",errors));
                HighLevelWarGameEngine.Instance.EnterBattleStageGroup(input);
            }
            catch(Exception e){m_Front.LoadError=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0775")+e.Message;m_Front.Loading=false;Refresh();}
        }
        private void ReleasePreview(){m_View.Preview.sprite=null;preview?.Dispose();preview=null;previewMap=null;}
        protected override void OnCrownDestroy()=>ReleasePreview();
        protected override void OnUiHide(){m_View.First.Requested=m_View.Fog.Requested=null;m_View.Popup.Cancel(false);ReleasePreview();}
        protected override void OnUiClose(){m_View.First.Requested=m_View.Fog.Requested=null;ReleasePreview();m_View.Popup.ClearButtons();m_Roles.Clear();m_Front=null;}
    }
}
