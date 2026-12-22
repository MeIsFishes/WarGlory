using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable]
    public struct CrownCell : IEquatable<CrownCell>
    {
        public int X,Y;
        public CrownCell(int x,int y) { X=x; Y=y; }
        public bool Equals(CrownCell b) => X==b.X && Y==b.Y;
        public override bool Equals(object o) => o is CrownCell b && Equals(b);
        public override int GetHashCode() => unchecked(X*397^Y);
        public int Distance(CrownCell b) => Math.Abs(X-b.X)+Math.Abs(Y-b.Y);
        public override string ToString() => X+","+Y;
    }
    [Serializable] public sealed class CrownTerrainPlacement { public CrownCell Cell; public CrownTerrain Terrain; }
    [Serializable] public sealed class CrownTerrainArt
    {
        public string Id,Name,SpriteKey;
        public CrownTerrain Terrain;
        public bool BuildingOnly;
        // Full-frame road material; shape is derived from adjoining rule cells.
        public bool RoadSurface;
        [Range(0,3)] public int QuarterTurns;
    }
    [Serializable] public sealed class CrownBuildingDecoration { public CrownCell Cell; public string ArtId; }
    [Serializable] public sealed class CrownBuildingTemplate
    {
        public string Id,Name,SpriteKey;
        public bool Headquarters;
        public CrownFaction Faction;
        public int Tier=1;
        // Transparent architecture uses the same continuous ground as the surrounding map.
        public bool UseMapGround;
        // Asset-authoring metadata, bound to the model; never a map placement choice.
        public bool UseChromaMatte;
        // Offsets are relative to the placement anchor (0,0), included exactly once.
        public List<CrownCell> Footprint=new();
        public Vector2 ModelSize=new(2,2),ModelOffset=new(.5f,.5f);
        // Normalized sprite UV rectangles, bottom-left origin; ground is never an occluder.
        public List<Rect> Occluders=new();
        // Authored roof areas eligible for owner coloring; independent of occlusion.
        public List<Rect> OwnershipTintRegions=new();
        public bool OwnershipTintStraw;
        [Range(.1f,1f)] public float ClothBrightness=1f;
        // Ground-only UV areas that may share the road material underneath this model.
        // These are model authoring data, never a second placement/footprint selector.
        public List<Rect> RoadGroundRegions=new();
        public CrownBuildingRoadProfile Roads=new();
        public void Validate()
        {
            Roads?.Validate(Id);
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(SpriteKey) ||
                SpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0 || Footprint==null || Footprint.Count==0 ||
                !float.IsFinite(ModelSize.x) || !float.IsFinite(ModelSize.y) || ModelSize.x<=0 || ModelSize.y<=0 ||
                !float.IsFinite(ModelOffset.x) || !float.IsFinite(ModelOffset.y) ||
                !float.IsFinite(ClothBrightness) || ClothBrightness<.1f || ClothBrightness>1f)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0483")+Id);
            var cells=new HashSet<CrownCell>();
            foreach(var c in Footprint)if(!cells.Add(c))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0484")+Id);
            if(!cells.Contains(new CrownCell(0,0)))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0485")+Id);
            if(Headquarters && (Tier<1 || Tier>3 || Footprint.Count!=4 || !cells.Contains(new CrownCell(1,0)) || !cells.Contains(new CrownCell(0,1)) || !cells.Contains(new CrownCell(1,1))))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0486")+Id);
            if(Occluders==null || Occluders.Count>4)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0487")+Id);
            foreach(var r in Occluders)
                if(!float.IsFinite(r.x) || !float.IsFinite(r.y) || !float.IsFinite(r.width) || !float.IsFinite(r.height) ||
                    r.xMin<0 || r.yMin<0 || r.xMax>1 || r.yMax>1 || r.width<=0 || r.height<=0)
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0488")+Id);
            if(OwnershipTintRegions!=null)
            {
                if(OwnershipTintRegions.Count>8)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0489")+Id);
                foreach(var r in OwnershipTintRegions)
                    if(!float.IsFinite(r.x) || !float.IsFinite(r.y) || !float.IsFinite(r.width) || !float.IsFinite(r.height) ||
                        r.xMin<0 || r.yMin<0 || r.xMax>1 || r.yMax>1 || r.width<=0 || r.height<=0)
                        throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0490")+Id);
            }
            if(RoadGroundRegions!=null)
            {
                if(RoadGroundRegions.Count>8)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0491")+Id);
                foreach(var r in RoadGroundRegions)
                    if(!float.IsFinite(r.x) || !float.IsFinite(r.y) || !float.IsFinite(r.width) || !float.IsFinite(r.height) ||
                        r.xMin<0 || r.yMin<0 || r.xMax>1 || r.yMax>1 || r.width<=0 || r.height<=0)
                        throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0492")+Id);
            }
        }
    }
    [Serializable] public sealed class CrownSettlementShadowRegion
    {
        public List<Vector2> Points=new();
        [Range(0,1)] public float Strength=.6f;
        [Range(.002f,.12f)] public float Feather=.025f;
    }
    [Serializable] public sealed class CrownSettlementShadowAnnotation
    {
        public const int MaxRegions=20,MaxEdges=96;
        public string SpriteKey;
        public bool IncludeProjection;
        public List<CrownSettlementShadowRegion> Regions=new();
        public List<CrownSettlementShadowRegion> MirroredRegions=new();
        public void Validate()
        {
            if(string.IsNullOrWhiteSpace(SpriteKey) || SpriteKey.IndexOfAny(new[]{'/', '\\', '.'})>=0)
                throw new ArgumentException("Invalid settlement shadow annotation: "+SpriteKey);
            ValidateRegions(Regions);
            ValidateRegions(MirroredRegions);
        }
        private void ValidateRegions(List<CrownSettlementShadowRegion> regions)
        {
            if(regions==null || regions.Count>MaxRegions)
                throw new ArgumentException("Invalid settlement shadow regions: "+SpriteKey);
            int edgeCount=0;
            foreach(var region in regions)
            {
                if(region?.Points==null || region.Points.Count<3 || !float.IsFinite(region.Strength) ||
                    region.Strength<0 || region.Strength>1 || !float.IsFinite(region.Feather) ||
                    region.Feather<.002f || region.Feather>.12f)
                    throw new ArgumentException("Invalid settlement shadow region: "+SpriteKey);
                edgeCount+=region.Points.Count;
                for(int i=0;i<region.Points.Count;i++)
                {
                    var p=region.Points[i];
                    if(!CrownSettlementLayoutDocument.Finite(p) || p.x<-1 || p.x>2 || p.y<-1 || p.y>2 ||
                        (p-region.Points[(i+1)%region.Points.Count]).sqrMagnitude<.0000001f)
                        throw new ArgumentException("Invalid settlement shadow vertex: "+SpriteKey);
                }
            }
            if(edgeCount>MaxEdges)throw new ArgumentException("Too many settlement shadow edges: "+SpriteKey);
        }
    }
    [Serializable] public sealed class CrownUnitPlacement
    {
        public string UnitId; public int Owner; public CrownCell Cell; public int Hp=-1, Shield=-1;
    }
    [Serializable] public sealed class CrownBuildingDefinition
    {
        // Tier applies to headquarters progression only; settlements use RecruitmentEnabled.
        public string Id,Name; public bool Headquarters; public int Tier=1,Owner=-1,Food,Gold;
        public int SupplyCapacity=10;
        public bool SpawnPoint;
        public string TemplateId;
        // Gameplay CSV id; TemplateId above remains the visual model id.
        public string SettlementTemplateId;
        public CrownSettlementMenuDefinition SettlementMenu = new();
        [UnityEngine.Serialization.FormerlySerializedAs("Center")] public CrownCell Anchor; public List<CrownCell> Members=new();
        public List<CrownUnitPlacement> Guards=new();
        public List<CrownBuildingDecoration> Decorations=new();
        public Vector2 Centroid
        {
            get { var sum=new Vector2(Anchor.X,Anchor.Y);foreach(var cell in Members)sum+=new Vector2(cell.X,cell.Y);return sum/(Members.Count+1); }
        }
        public bool Contains(CrownCell c) => Anchor.Equals(c) || Members.Contains(c);
    }
    [Serializable] public sealed class CrownMapDefinition
    {
        public int MaxPlayers=2;
        public int[] DefaultTeams=Array.Empty<int>();
        public string DescriptionKey;
        public string Description;
        public bool IsCustom;
        public string Id,Name; public int Width=24,Height=18,InitialFood=200,InitialGold=50;
        public int BattleLayoutRevision;
        public string Objective;
        public List<CrownTerrainPlacement> Terrain=new();
        public List<CrownBuildingDefinition> Buildings=new();
        public List<CrownUnitPlacement> Units=new();
        public bool InBounds(CrownCell c) => c.X>=0 && c.Y>=0 && c.X<Width && c.Y<Height;
        public CrownTerrainPlacement TerrainAt(CrownCell c)
        {
            for(int i=Terrain.Count-1;i>=0;i--)if(Terrain[i]!=null && Terrain[i].Cell.Equals(c))return Terrain[i];
            return null;
        }
        public CrownTerrain BaseTerrain(CrownCell c)
        {
            return TerrainAt(c)?.Terrain??CrownTerrain.Plain;
        }
        public void Validate(bool checkUnits=true)
        {
            var problems = SimplePool<List<CrownMapProblem>>.Alloc();
            try { CrownMapValidation.CollectCore(this, problems, checkUnits); CrownMapValidation.ThrowIfAny(problems); }
            finally { problems.CollectToPool(); }
        }

    }
    [CreateAssetMenu(fileName="CrownMapCatalogData",menuName="HighLevelWar/Crown Map Catalog")]
    public sealed class CrownMapCatalogData : BbxScriptableObject
    {
        public List<CrownMapDefinition> Maps=new();
        private readonly List<CrownMapDefinition> m_CustomMaps = new();
        private readonly List<string> m_CustomMapProblems = new();
        public IReadOnlyList<string> CustomMapProblems => m_CustomMapProblems;
        public IEnumerable<CrownMapDefinition> AllMaps
        {
            get
            {
                foreach (var map in Maps) yield return map;
                foreach (var map in m_CustomMaps) yield return map;
            }
        }
        public void RefreshCustomMaps(CrownCustomMapStorage storage = null)
        {
            storage ??= new CrownCustomMapStorage();
            var replacement = new List<CrownMapDefinition>();
            var problems = new List<string>();
            try
            {
                foreach (var entry in storage.List(true))
                {
                    if (entry.Problem != null) { problems.Add(entry.Name + ": " + entry.Problem); continue; }
                    try
                    {
                        var map = storage.Load(entry.Id, true);
                        if (Maps.Exists(builtIn => builtIn.Id == map.Id))
                            throw new ArgumentException("Custom map ID conflicts with a built-in map");
                        CrownMapEditingRules.ImportSettlementTemplates(map);
                        foreach (var building in map.Buildings) CrownSettlementTemplateCsvData.ValidateInstance(this, building);
                        ValidateMap(map);
                        replacement.Add(map);
                    }
                    catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException || error is ArgumentException)
                    { problems.Add(entry.Name + ": " + error.Message); }
                }
            }
            catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException)
            {
                m_CustomMapProblems.Clear();
                m_CustomMapProblems.Add(error.Message);
                return; // A transient directory failure must not remove the known published catalog.
            }
            m_CustomMaps.Clear();
            m_CustomMaps.AddRange(replacement);
            m_CustomMapProblems.Clear();
            m_CustomMapProblems.AddRange(problems);
        }
        public List<CrownTerrainArt> TerrainArt=new();
        public List<CrownBuildingTemplate> BuildingTemplates=new();
        public List<CrownSettlementShadowAnnotation> SettlementShadows=new();
        public CrownSettlementShadowAnnotation SettlementShadow(string spriteKey)
        {
            if(SettlementShadows!=null)
                foreach(var entry in SettlementShadows)
                    if(entry!=null && entry.SpriteKey==spriteKey)return entry;
            return null;
        }
        public void ValidateSettlementShadows()
        {
            if(SettlementShadows==null)throw new ArgumentException("Missing settlement shadow annotations.");
            var keys=new HashSet<string>(StringComparer.Ordinal);
            foreach(var entry in SettlementShadows)
            {
                if(entry==null || !keys.Add(entry.SpriteKey))throw new ArgumentException("Duplicate settlement shadow: "+entry?.SpriteKey);
                entry.Validate();
            }
        }
        public int HeadquartersSchema;
        public int VillageIncomeRevision;
        public CrownBuildingTemplate Template(string id)=>BuildingTemplates.Find(t=>t.Id==id);
        public CrownBuildingTemplate HeadquartersTemplate(CrownFaction faction,int tier)
            =>Template(CrownHeadquartersCsvData.Get(faction,Mathf.Clamp(tier,1,3)).TemplateId);
        public void ValidateTemplateInstance(CrownBuildingDefinition building)
        {
            if(string.IsNullOrEmpty(building.TemplateId))return; // Pre-template authored maps remain readable until migrated.
            var template=Template(building.TemplateId);
            if(template==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0507")+building.TemplateId);
            if(template.Headquarters!=building.Headquarters)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0508")+building.Id);
            template.Validate();
            var expected=new HashSet<CrownCell>();
            foreach(var p in template.Footprint)expected.Add(new CrownCell(building.Anchor.X+p.X,building.Anchor.Y+p.Y));
            var actual=new HashSet<CrownCell>(building.Members);
            if(!actual.Add(building.Anchor) || actual.Count!=building.Members.Count+1 || !actual.SetEquals(expected))
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0509")+building.Id);
        }
        public CrownTerrainArt ArtAt(CrownMapDefinition map,CrownCell cell)
        {
            var building=map.Buildings.Find(b=>b.Contains(cell));
            string id=building?.Decorations.Find(d=>d.Cell.Equals(cell))?.ArtId;
            return string.IsNullOrEmpty(id)?null:TerrainArt.Find(a=>a.Id==id);
        }
        public string TerrainSpriteKey(CrownMapDefinition map,CrownCell cell)
            =>ArtAt(map,cell)?.SpriteKey??"Crown_Terrain_Plain_Quiet";
        public void PaintTerrain(CrownMapDefinition map,CrownCell cell,CrownTerrain terrain,string artId=null)
        {
            if(!map.InBounds(cell))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0510")+cell);
            if(!Enum.IsDefined(typeof(CrownTerrain),terrain))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0511"));
            var art=ValidateArt(terrain,artId);
            if(art!=null && !art.BuildingOnly)throw new ArgumentException("Terrain artwork is assigned by CrownTerrainAdapter; only village decorations may be selected.");
            var building=map.Buildings.Find(b=>b.Contains(cell));
            if(building!=null && terrain!=CrownTerrain.Plain && terrain!=CrownTerrain.Road)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0512"));
            if(art?.BuildingOnly==true)
            {
                if(building==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0513"));
                if(map.BaseTerrain(cell)!=terrain)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0514"));
                building.Decorations.RemoveAll(d=>d.Cell.Equals(cell));
                building.Decorations.Add(new CrownBuildingDecoration{Cell=cell,ArtId=artId});
                return;
            }
            building?.Decorations.RemoveAll(d=>d.Cell.Equals(cell));
            map.Terrain.RemoveAll(t=>t.Cell.Equals(cell));
            map.Terrain.Add(new CrownTerrainPlacement{Cell=cell,Terrain=terrain});
        }
        private CrownTerrainArt ValidateArt(CrownTerrain terrain,string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            var art=TerrainArt.Find(a=>a.Id==id);
            if(art==null || art.Terrain!=terrain)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0515")+id);
            return art;
        }
        public void Validate(bool checkUnits=true,bool checkMaps=true)
        {
            var templateIds=new HashSet<string>();
            foreach(var template in BuildingTemplates)
            {
                if(template==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0516"));
                template.Validate();
                if(!templateIds.Add(template.Id))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0517")+template.Id);
            }
            var artIds=new HashSet<string>();
            foreach(var art in TerrainArt)
                if(art==null || string.IsNullOrWhiteSpace(art.Id) || !artIds.Add(art.Id) || string.IsNullOrWhiteSpace(art.Name) ||
                    string.IsNullOrWhiteSpace(art.SpriteKey) || art.SpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0 ||
                    art.QuarterTurns<0 || art.QuarterTurns>3 || !Enum.IsDefined(typeof(CrownTerrain),art.Terrain) ||
                    (art.RoadSurface && (art.Terrain!=CrownTerrain.Road || art.BuildingOnly)))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0518"));
            var ids=new HashSet<string>();
            foreach(var map in Maps)
            {
                if(map==null || string.IsNullOrWhiteSpace(map.Id) || !ids.Add(map.Id)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0519")+map?.Id);
                if(checkMaps)ValidateMap(map,checkUnits);
            }
        }
        public void ValidateMap(CrownMapDefinition map,bool checkUnits=true)
        {
            var problems = SimplePool<List<CrownMapProblem>>.Alloc();
            try { CollectMapProblems(map, problems, checkUnits); CrownMapValidation.ThrowIfAny(problems); }
            finally { problems.CollectToPool(); }
        }
        public void CollectMapProblems(CrownMapDefinition map, List<CrownMapProblem> problems, bool checkUnits = true, bool authoredTemplates = false)
        {
            CrownMapValidation.CollectCore(map, problems, checkUnits);
            if (map?.Terrain == null || map.Buildings == null || map.Units == null) return;
            bool combinationReady = true;
            foreach (var building in map.Buildings)
            {
                if (building?.Members == null || building.Guards == null) { combinationReady = false; continue; }
                Check(() => ValidateTemplateInstance(building), "CROWN_EDITOR_ValidationTemplate", building);
                if (authoredTemplates)
                {
                    Check(() => CrownSettlementTemplateCsvData.ValidateInstance(this, building, false), "CROWN_EDITOR_ValidationTemplate", building);
                    if (string.IsNullOrWhiteSpace(building.Name))
                        problems.Add(new CrownMapProblem("CROWN_EDITOR_SettlementNameRequired", building.Anchor, building.Id));
                }
                combinationReady &= Check(() => CrownSettlementMenuRules.ValidateMenu(building, this), "CROWN_EDITOR_ValidationMenu", building);
                if (building.Decorations == null)
                    problems.Add(new CrownMapProblem("CROWN_EDITOR_IncompleteSettlement", building.Anchor, building.Id));
                else
                {
                    var decorated = SimplePool<HashSet<CrownCell>>.Alloc();
                    try
                    {
                        foreach (var decoration in building.Decorations)
                        {
                            if (decoration == null || !building.Contains(decoration.Cell) || !decorated.Add(decoration.Cell))
                            { problems.Add(new CrownMapProblem("CROWN_EDITOR_InvalidDecoration", decoration?.Cell ?? building.Anchor, building.Id, LocApi.GetLocText(building.Name))); continue; }
                            Check(() =>
                            {
                                if (ValidateArt(map.BaseTerrain(decoration.Cell), decoration.ArtId)?.BuildingOnly != true)
                                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidDecoration", LocApi.GetLocText(building.Name)));
                            }, "CROWN_EDITOR_ValidationDecoration", building, decoration.Cell);
                        }
                    }
                    finally { decorated.CollectToPool(); }
                }
            }
            if (combinationReady) Check(() => CrownSettlementCombinationRules.Validate(map), "CROWN_EDITOR_ValidationCombination", null);
            bool Check(Action action, string locKey, CrownBuildingDefinition building, CrownCell? cell = null)
            {
                try { action(); return true; }
                catch (ArgumentException error)
                {
                    problems.Add(new CrownMapProblem(locKey, cell ?? building?.Anchor, building?.Id, building == null ? LocApi.GetLocText(map.Name) : LocApi.GetLocText(building.Name), error.Message));
                    return false;
                }
            }
        }
        protected override void OnLoad()
        {
            // Invalid individual maps remain visible with a reason in the setup page.
            Validate(false,false);
            ValidateSettlementShadows();
            DataApi.SetData(this);
        }
        public CrownMapDefinition Find(string id) => Maps.Find(m=>m.Id==id) ?? m_CustomMaps.Find(m=>m.Id==id);
        protected override void OnUnload() { m_CustomMaps.Clear(); m_CustomMapProblems.Clear(); DataApi.ReleaseData<CrownMapCatalogData>(); }
    }
}
