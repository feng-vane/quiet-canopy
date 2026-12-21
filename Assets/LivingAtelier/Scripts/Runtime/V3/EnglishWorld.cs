using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atelier.V2
{
    /// <summary>English presentation copies. Stable keys, source assets and placement data stay intact.</summary>
    public sealed class EnglishWorld : MonoBehaviour
    {
        readonly List<ScriptableObject> owned=new List<ScriptableObject>();
        readonly Dictionary<ItemDefinition,ItemDefinition> items=new Dictionary<ItemDefinition,ItemDefinition>();
        bool applied;

        public static void Apply(SpatialAtelier app)
        {
            if(!app)return;
            var owner=app.GetComponent<EnglishWorld>()??app.gameObject.AddComponent<EnglishWorld>();
            if(owner.applied)return;
            owner.applied=true;
            app.typeface=Resources.Load<TMP_FontAsset>("GalleryFonts/SourceSans3") ?? app.typeface;
            app.catalogItems=app.catalogItems.Select(owner.Item).ToArray();
            if(app.plan){app.plan=ClonePlan(app.plan);owner.owned.Add(app.plan);}
            if(app.nursery)
            {
                foreach(var plot in app.nursery.plots??Array.Empty<NurseryPlot>())
                    if(plot&&plot.definition)plot.definition=owner.Item(plot.definition);
                if(app.nursery.legacyItems!=null)app.nursery.legacyItems=app.nursery.legacyItems.Select(owner.Item).ToArray();
            }
            TranslateScene(app.gameObject.scene,app.typeface);
        }

        ItemDefinition Item(ItemDefinition source)
        {
            if(!source)return null;
            if(items.TryGetValue(source,out var existing))return existing;
            var copy=CloneItem(source);items.Add(source,copy);owned.Add(copy);return copy;
        }

        void OnDestroy()
        {
            foreach(var copy in owned)
                if(copy){if(Application.isPlaying)Destroy(copy);else DestroyImmediate(copy);}
            owned.Clear();items.Clear();
        }

        /// <summary>The caller owns the returned transient copy. Never writes to the authoring asset.</summary>
        public static ItemDefinition CloneItem(ItemDefinition source)
        {
            if(!source)return null;
            var copy=Instantiate(source);copy.name=source.name+" (English)";copy.hideFlags=HideFlags.DontSave;
            if(Catalog.TryGetValue(source.id,out var entry))
            {
                copy.title=entry.title;copy.description=entry.description;copy.materials=entry.materials;
                if(source.IsPlant&&source.botany?.days>0&&Plants.TryGetValue(source.id,out var plant))
                {
                    copy.description=plant.description;copy.materials=plant.form;
                    copy.botany=new BotanyProfile{latin=source.botany.latin?.Replace('‘','\'').Replace('’','\''),form=plant.form,lightLabel=plant.light,
                        habit=plant.habit,change=plant.change,days=source.botany.days,potScale=source.botany.potScale,
                        adultViews=source.botany.adultViews};
                }
                else if(source.IsPlant&&LegacyPlants.TryGetValue(source.id,out var legacy))
                {copy.title=legacy.title;copy.description=legacy.description;copy.materials=legacy.materials;}
                else if(source.fusion!=FusionForm.None&&FusionPlants.TryGetValue(source.id,out var fusion))
                {
                    var b=source.botany;
                    copy.botany=new BotanyProfile{latin=b?.latin,form=fusion.form,lightLabel="",habit="",change=fusion.change,
                        days=b?.days??1,potScale=b?.potScale??0,adultViews=b?.adultViews};
                }
            }
            copy.dimensions=Dimensions(source.dimensions);
            copy.placementRule=TranslateRule(source);
            copy.sourceRecord=source.sourceRecord?.Replace("AI 辅助程序建模","AI-assisted procedural modelling")
                .Replace("本工程定制","Custom-made for this project").Replace("本工程原作","Original work for this project")
                .Replace("本工程建模","Modelled for this project");
            return copy;
        }

        public static SpatialPlan ClonePlan(SpatialPlan source)
        {
            if(!source)return null;
            var copy=Instantiate(source);copy.name=source.name+" (English)";copy.hideFlags=HideFlags.DontSave;
            copy.rooms=source.rooms.Select((room,index)=>new StudyRoom{
                title=RoomTitle(room.title,index),lesson=RoomLesson(source.Residence,index),
                floor=room.floor,doorway=room.doorway,entry=room.entry}).ToArray();
            return copy;
        }

        static string RoomTitle(string title,int index)
        {
            switch(title)
            {
                case "会客厅":return "Living Room";
                case "窗边书房":return "Window Study";
                case "家庭公共区":return "Family Room";
            }
            return ContainsHan(title)?new[]{"Living Room","Window Study","Family Room"}[Mathf.Clamp(index,0,2)]:title;
        }
        static string RoomLesson(bool residence,int index)
        {
            if(residence)return new[]{
                "Follow the rug from the sofa to the table, then look back at the TV wall.",
                "Explore the desk, side table and plant shelf to discover three arrangement ideas.",
                "Collect matching exhibits, fill the outlines, then add plants to the cabinet and shelf."
            }[Mathf.Clamp(index,0,2)];
            return new[]{"Study the furniture and plants in the finished room.",
                "Observe how the desk, chair and nearby plants share the space.",
                "Collect matching exhibits and place them in the outlines to open the workshop."
            }[Mathf.Clamp(index,0,2)];
        }

        public static bool ContainsHan(string text)=>text!=null&&text.Any(c=>c>='\u3400'&&c<='\u9fff');
        static string Dimensions(string value)=>value?.Replace("成年株高","Mature height").Replace("成熟预留","Mature footprint")
            .Replace("适配直径","Fits a planter of diameter").Replace("的种植位","").Replace("标准尺寸","Standard size")
            .Replace("机身宽","body width").Replace("最深","max. depth").Replace("冠幅","spread").Replace("英寸","in")
            .Replace("约","Approx.").Replace("宽","W").Replace("深","D").Replace("高","H").Replace("米","m")
            .Replace("，",", ").Replace('　',' ');
        static string TranslateRule(ItemDefinition item)
        {
            if(item.id=="A01")return "Aim at a solid wall, set the height and release.\nKeep each pot fully on the shelf.";
            if(item.id=="F14")return "Match the wall outline. In the Creative Studio,\nchoose any solid wall.";
            if(item.wallMounted)return "Collect it and take it from the library.\nAim at a solid wall and release to hang it.";
            if(item.floorCover)return "Aim at exposed floor inside the outline.\nFurniture can stand on the rug.";
            if(item.IsPlant)return item.botany?.days>0?
                "Grow to maturity, then collect. Match its outline,\nor use a free floor spot or planter.":
                "Use a standalone pot or an empty planter.\nMatch the indicated outline in the model rooms.";
            if(item.fusion!=FusionForm.None)return "Place on the floor. Leave room for mature foliage\nand keep the walkway clear.";
            return "Place on the floor and keep the walkway clear.\nMatch the item and direction in each outline.";
        }

        public static void TranslateScene(Scene scene,TMP_FontAsset bodyFont=null)
        {
            if(!scene.IsValid()||!scene.isLoaded)return;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string translated=TranslateSign(label.text);
                    if(translated=="01 CANOPIES & BROAD LEAVES"||translated=="02 SILVER & TRAILING FOLIAGE"||translated=="03 BLOOMS & ROSETTES")
                        label.color=new Color(.16f,.23f,.20f,1f);
                    // Exhibition titles keep their display serif. Body lettering shares the interface face.
                    if(bodyFont&&label.font&&(label.font.name=="AtelierSC SDF"||label.font.name=="LiberationSans SDF"))
                        label.font=bodyFont;
                    translated=Regex.Replace(translated,@"^0[1-4]\s+","");
                    translated=Regex.Replace(translated,@"(?i)(Spatial (?:Design|Studies))\s*/\s*(?:Study\s*)?0[1-4]$","$1");
                    if(string.IsNullOrWhiteSpace(translated))continue;
                    float size=label.fontSize;
                    label.text=translated;
                    // Existing signs keep their mounting, bounds and visual hierarchy.
                    label.enableAutoSizing=true;label.fontSizeMax=size;label.fontSizeMin=size*.65f;
                }
        }

        static string SignKey(string value)=>Regex.Replace(value??"",@"[ \t\u3000]+"," ").Trim();
        public static string TranslateSign(string value)
        {
            if(!ContainsHan(value))return value;
            string key=SignKey(value);
            if(Signs.TryGetValue(key,out var result))return result;
            var printed=Regex.Match(key,@"^<size=70%>([FAPXH]\d\d)</size> (.+)$");
            if(printed.Success){
                string id=printed.Groups[1].Value;
                string translated=TranslateSign(id+" "+printed.Groups[2].Value);
                return "<size=70%>"+id+"</size>  "+translated.Substring(id.Length).TrimStart();
            }
            var plaque=Regex.Match(key,@"^([FAPXH]\d\d)\s+.+$");
            if(plaque.Success&&Catalog.TryGetValue(plaque.Groups[1].Value,out var item))return plaque.Groups[1].Value+"   "+item.title;
            return value; // Unknown authoring text remains detectable by the English experience audit.
        }

        sealed class ItemCopy
        {
            public readonly string title,description,materials;
            public ItemCopy(string title,string description,string materials){this.title=title;this.description=description;this.materials=materials;}
        }
        sealed class PlantCopy
        {
            public readonly string description,form,light,habit,change;
            public PlantCopy(string description,string form,string light,string habit,string change)
            {this.description=description;this.form=form;this.light=light;this.habit=habit;this.change=change;}
        }

        static readonly Dictionary<string,ItemCopy> Catalog=new Dictionary<string,ItemCopy>{
            {"F01",new ItemCopy("Lounge chair","A curved oak back wraps\naround a soft linen cushion.","Oak, linen")},
            {"F02",new ItemCopy("Stone side table","A round travertine top rests\non three splayed oak legs.","Travertine, oak")},
            {"F03",new ItemCopy("Twin-planter bench","An oak seat joins two ceramic\nplanters, each holding one plant.","Oak, ceramic")},
            {"F04",new ItemCopy("Louvered planter","Turn the wooden louvers to adjust the\nlight reaching the two planting troughs.","Oak louvers, ceramic")},
            {"F05",new ItemCopy("Ring floor lamp","A linen shade casts warm light above a\nslender stem and a steady stone base.","Linen, metal, stone")},
            {"F06",new ItemCopy("Clay planter","An unglazed pot has a tapered body,\nrounded rim and space for one plant.","Unglazed clay")},
            {"F07",new ItemCopy("Two-seat sofa","Low arms frame a calm gathering place.\nLeave a clear path behind the sofa.","Oak, woven fabric")},
            {"F08",new ItemCopy("Dining table","A long rounded top leaves room\nfor end seats and shared activities.","Oak, walnut")},
            {"F09",new ItemCopy("Window desk","A slim top and drawer sit on metal trestles,\nready for light from a side window.","Oak, metal")},
            {"F10",new ItemCopy("Work chair","A curved wooden back supports the\nseat. Leave room to pull the chair out.","Wood, dark metal")},
            {"F11",new ItemCopy("Open bookcase","Shallow shelves keep books near the\ndesk while leaving the walkway open.","Oak, walnut")},
            {"F12",new ItemCopy("Stone-top cabinet","A stone counter and three wooden\ndoors create a low line of wall storage.","Stone, walnut")},
            {"F13",new ItemCopy("Platform bed","A low oak platform supports a\nmattress beneath a broad headboard.","Oak, linen")},
            {"F14",new ItemCopy("Slim-frame TV","A large, slim screen with a concealed\nwall bracket faces the seating area.","Graphite metal, dark glass")},
            {"H01",new ItemCopy("Planter bookcase","Open shelving and two hanging planters\nbring books and greenery together.","Metal frame, oak, ceramic")},
            {"H02",new ItemCopy("Garden lamp","A lamp rises from a planter, combining\nwarm light and a growing surface.","Ceramic, metal, fabric shade")},
            {"A01",new ItemCopy("Plant wall shelf","A tapered oak shelf offers a wide\nplanting area and a quiet, narrow end.","Oak, walnut, dark metal")},
            {"A02",new ItemCopy("Ginkgo print","A botanical study on paper sits\ninside a slim wooden frame.","Walnut, paper, plant print")},
            {"A03",new ItemCopy("Fern print","A small framed fern study adds\ndetail beside the writing desk.","Walnut, paper, plant print")},
            {"A04",new ItemCopy("Family art rail","Two botanical studies hang from\nbrass clips on a wooden rail.","Oak, paper, brass clips")},
            {"A05",new ItemCopy("Woven rug","A low woven rug with linen binding\nbrings the seating group together.","Woven fabric, linen binding")},
            {"P01",new ItemCopy("Corkscrew rush","Short green stems grow into\na loose tangle of spirals.","Spiral stems")},
            {"P02",new ItemCopy("African violet","Soft rosette leaves surround\nclusters of violet flowers.","Low rosette")},
            {"P03",new ItemCopy("Spider plant","Arching narrow leaves frame\nrunners bearing young plantlets.","Trailing runners")},
            {"P04",new ItemCopy("Monstera","Broad split leaves spread on long stalks.","Split leaves")},
            {"P05",new ItemCopy("Fiddle-leaf fig","Large fiddle-shaped leaves grow\nin layers on woody branches.","Woody branches")},
            {"P06",new ItemCopy("Snake plant","Upright sword leaves gain warm\ngolden edges as they mature.","Upright sword leaves")},
            {"P07",new ItemCopy("Peace lily","White spathes rise above a\ncluster of deep green leaves.","White spathes")},
            {"P08",new ItemCopy("Chinese evergreen","Silver markings spread across mature\nleaves with dark green margins.","Silver-green leaves")},
            {"P09",new ItemCopy("Bird of paradise","Orange flowers rise between\ntall paddle-shaped leaves.","Orange flowers")},
            {"P10",new ItemCopy("Areca palm","Slender leaflets form a light\ncanopy of tall, arching fronds.","Arching fronds")},
            {"P11",new ItemCopy("Boston fern","Young curled fronds open\ninto a dense, trailing canopy.","Trailing fronds")},
            {"P12",new ItemCopy("Lavender","Purple flower spikes rise above\nnarrow silver-grey foliage.","Purple flower spikes")},
            {"P13",new ItemCopy("Golden sedum","Fleshy rosettes branch outward\nand develop warm golden leaf tips.","Golden fleshy leaves")},
            {"X01",new ItemCopy("Clematis screen","Three vines climb a wooden screen,\nopening ivory, rose and lavender flowers.","Walnut, dark rods, brass wire")},
            {"X02",new ItemCopy("Ginkgo lamp","A ginkgo canopy grows beneath a broad\nshade, rooted in a low stone planter.","Stone planter, metal, fabric")},
            {"X03",new ItemCopy("Living-seam table","Ferns line a seam between wood and\nstone, leaving both sides free for cups.","Stone, oak, lined root bed")},
            {"X04",new ItemCopy("Fern washstand","A separate fern trough borders the\nstone basin, leaving the bowl clear.","Stone, walnut, brass tap")}
        };

        static readonly Dictionary<string,PlantCopy> Plants=new Dictionary<string,PlantCopy>{
            {"P01",new PlantCopy(Catalog["P01"].description,"Spiral stems","Bright, moist","Keep roots moist in a bright spot.\nThe curled green parts are stems.","A few short stems lengthen into\na loose tangle of green spirals.")},
            {"P02",new PlantCopy(Catalog["P02"].description,"Low rosette","Indirect light","Use bright indirect light and\nloose soil. Water beside the roots.","Soft leaves form a rosette, followed\nby buds and clusters of violet flowers.")},
            {"P03",new PlantCopy(Catalog["P03"].description,"Trailing runners","Part shade","Place in bright indirect light. New\nplantlets form at the runner tips.","Narrow leaves arch outward while\nlong runners develop small rosettes.")},
            {"P04",new PlantCopy(Catalog["P04"].description,"Split leaves","Indirect light","A tropical climber that prefers\nwarmth and bright indirect light.","Young whole leaves become broad\nsplit leaves on spreading stalks.")},
            {"P05",new PlantCopy(Catalog["P05"].description,"Woody branches","Bright indirect","Provide bright indirect\nlight and well-drained soil.","Woody stems rise and large\nfiddle-shaped leaves spread in layers.")},
            {"P06",new PlantCopy(Catalog["P06"].description,"Upright sword leaves","Part shade","Tolerates part shade. Use free-draining\nsoil and let it dry before watering.","Short leaves grow into a tall fan\nwith contrasting golden edges.")},
            {"P07",new PlantCopy(Catalog["P07"].description,"White spathes","Part shade, moist","Keep warm in bright indirect light,\nwith the root zone lightly moist.","White spathes appear among mature\nleaves, each around a pale upright spadix.")},
            {"P08",new PlantCopy(Catalog["P08"].description,"Silver-green leaves","Part shade","Prefers warmth, indirect light and\nloose soil. Avoid harsh direct sun.","Green leaves broaden and reveal silver\ncentres inside dark green margins.")},
            {"P09",new PlantCopy(Catalog["P09"].description,"Orange flowers","Bright sun","Provide bright sunlight,\nwarmth and good drainage.","Tall paddle leaves open and orange\nflowers rise from boat-shaped bracts.")},
            {"P10",new PlantCopy(Catalog["P10"].description,"Arching fronds","Bright indirect","Grows in clumps in warm, humid\nconditions with bright indirect light.","Young fronds arch upward, forming\na light canopy of slender leaflets.")},
            {"P11",new PlantCopy(Catalog["P11"].description,"Trailing fronds","Part shade, moist","Provide moist air and filtered light.\nAvoid leaving the root ball dry.","Curled young fronds open into a\nlow, trailing mass of small leaflets.")},
            {"P12",new PlantCopy(Catalog["P12"].description,"Purple flower spikes","Sun, airflow","Likes sunlight, airflow and good\ndrainage near a bright window.","Green spikes rise above silver-grey\nleaves, then open in purple whorls.")},
            {"P13",new PlantCopy(Catalog["P13"].description,"Golden leaves","Sun, low water","Likes bright light and well-drained\nsoil. Its fleshy leaves store water.","Pale green shoots branch into many\nrosettes with warm golden tips.")}
        };
        static readonly Dictionary<string,PlantCopy> FusionPlants=new Dictionary<string,PlantCopy>{
            {"X01",new PlantCopy("","Three-colour vines","","","Shoots climb, leaves branch outward,\nthen three flower colours fill the screen.")},
            {"X02",new PlantCopy("","Autumn foliage","","","Branches rise, fan leaves open, then the\ncanopy turns gold beneath the shade.")},
            {"X03",new PlantCopy("","Fern-lined seam","","","Green shoots follow the seam; fern tips\nopen and small moss mounds join together.")},
            {"X04",new PlantCopy("","Waterside fronds","","","Shoots branch into delicate trailing\nfronds, leaving the washbasin open.")}
        };
        // Earlier editions used several IDs for different botanical models. Keep those descriptions accurate.
        static readonly Dictionary<string,ItemCopy> LegacyPlants=new Dictionary<string,ItemCopy>{
            {"P01",new ItemCopy("Fine-leaf reed","Upright narrow leaves form\na light, vertical cluster.","Upright narrow leaves")},
            {"P02",new ItemCopy("Broad-leaf plant","Broad, gently curved leaves open outward.","Broad curved leaves")},
            {"P03",new ItemCopy("Trailing vine","Fine stems carry a curtain\nof heart-shaped leaves.","Fine vines, heart-shaped leaves")},
            {"P04",Catalog["P04"]},{"P05",Catalog["P05"]},
            {"P06",new ItemCopy("Snake plant","Upright sword leaves carry\npale lengthwise markings.","Sword leaves, pale stripes")},
            {"P07",Catalog["P07"]},
            {"P08",new ItemCopy("Rubber plant","Thick oval leaves grow from woody stems.","Thick oval leaves, wood")},
            {"P09",Catalog["P09"]},{"P10",Catalog["P10"]},{"P11",Catalog["P11"]},{"P12",Catalog["P12"]},
            {"P13",new ItemCopy("Rosemary","Needle-like leaves line\nslender woody branches.","Needle leaves, woody stems")}
        };

        static readonly Dictionary<string,string> Signs=new Dictionary<string,string>{
            {"家庭公共区","Family Room"},
            {"会客厅","Living Room"},
            {"窗边书房","Window Study"},
            {"静冠展厅","Quiet Canopy"},
            {"植物与起居","Plants and Living Spaces"},
            {"植物标本","Botanical Collection"},
            {"家具研究","Furniture Studies"},
            {"空间设计研究","Spatial Design Studies"},
            {"住宅研究室","Residential Studies"},
            {"自由创作工坊","Creative Workshop"},
            {"林冠与大叶","Canopies and Broad Leaves"},
            {"花序与莲座","Flowers and Rosettes"},
            {"银叶与垂叶","Silver and Trailing Foliage"},
            {"共生家具","Living Furniture"},
            {"侧光、书桌与植物的相对位置","Side light, desk and planting"},
            {"沙发、石几与地毯的围合关系","Sofa, stone table and rug"},
            {"按轮廓完成自己的布置","Furnish the outlines"},
            {"静冠展厅 ／ 参观索引","Quiet Canopy / Visitor Guide"},
            {"藏品系列 ／ 家具","Collection / Furniture"},
            {"空间研究 ／ 导览","Spatial Studies / Guide"},
            {"空间研究 ／ 01","Spatial Studies / 01"},
            {"空间研究 ／ 02","Spatial Studies / 02"},
            {"空间研究 ／ 03","Spatial Studies / 03"},
            {"养护台 ／ 水壶与沙漏","Care bench / Watering can and hourglass"},
            {"会客厅 · 窗边书房 · 家庭公共区","Living Room \u00b7 Window Study \u00b7 Family Room"},
            {"西 植物标本 东 家具陈列\n北 住宅研究室","West: Plants    East: Furniture\nNorth: Residential Studies"},
            {"木作、植物与日常器物\n向前参观住宅研究室","Wood, plants and everyday objects\nResidential studies ahead"},
            {"空间设计研究 / 第 01 期","SPATIAL DESIGN / STUDY 01"},
            {"植物研究馆\n北侧样板房 / 西翼养护台","LIVING ATELIER\nModel rooms north / Care bench west"},
            {"折边植物墙架 / 壁挂配件","Plant shelf"},
            {"03 融合家具\n木作 · 种植 · 灯光","03 LIVING FURNITURE\nWood / Plants / Light"},
            {"03 家庭公共区","03 FAMILY ROOM"},
            {"03 家庭公共区\n窗边会客，围桌交流。","03 FAMILY ROOM\nGather by the window and table."},
            {"03 花序与莲座","03 BLOOMS & ROSETTES"},
            {"裂隙茶几 / 沿缝铺展","Living-seam table / Fern-lined seam"},
            {"培养器物 / 浇水壶 · 时间沙漏","CARE TOOLS / Watering can / Hourglass"},
            {"02 家具研究","02 FURNITURE STUDIES"},
            {"02 窗边书房\n侧窗照亮桌面，椅子靠近边桌。","02 WINDOW STUDY\nSide light, a desk and a nearby chair."},
            {"01 会客厅\n看成品与植物层次","01 LIVING ROOM\nExplore the finished room."},
            {"三间样板房 / 参观 · 观察 · 练习","MODEL ROOMS / Explore / Observe / Arrange"},
            {"02 窗边书房\n观察三处摆放关系","02 WINDOW STUDY\nDiscover three arrangement ideas."},
            {"02 细叶与垂叶","02 FINE & TRAILING FOLIAGE"},
            {"02 银叶与垂叶","02 SILVER & TRAILING FOLIAGE"},
            {"湿岸盥洗台 / 湿边分蘖","Fern washstand / Waterside fronds"},
            {"铁线莲花屏 / 三色花藤","Clematis screen / Three flower colours"},
            {"03 家庭公共区\n按虚影布置，完成后开放工坊","03 FAMILY ROOM\nFill the outlines to open the workshop."},
            {"01 会客厅\n沙发、地毯与茶几同轴。","01 LIVING ROOM\nSofa, rug and table share an axis."},
            {"04 自由创作工坊","04 CREATIVE WORKSHOP"},
            {"01 林冠与大叶","01 CANOPIES & BROAD LEAVES"},
            {"环庭银杏灯 / 银杏秋色","Ginkgo lamp / Autumn foliage"},
            {"02 窗边书房","02 WINDOW STUDY"},
            {"01 植物标本","01 BOTANICAL COLLECTION"}
        };
    }
}
