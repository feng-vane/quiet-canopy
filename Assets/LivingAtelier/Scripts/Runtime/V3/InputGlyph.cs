using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atelier.V2
{
    internal enum InputSymbol { None, Mouse, Left, HoldLeft, Right, Middle, Wheel, Release, Walk, E, Q, G }

    // Vector artwork at UI scale. The mouse always points upward, with only the active control filled.
    internal sealed class InputGlyph : MaskableGraphic
    {
        static readonly Color32 Outline=new Color32(239,242,228,255);
        static readonly Color32 Active=new Color32(238,195,111,255);
        static readonly Color32 Shell=new Color32(44,57,50,255);
        static readonly Color32 Shadow=new Color32(19,31,26,255);
        readonly TextMeshProUGUI[] marks=new TextMeshProUGUI[4];
        InputSymbol symbol;
        public string SymbolName=>symbol.ToString();
        internal float Span=>symbol==InputSymbol.None?0:symbol==InputSymbol.Walk?69:34;
        internal static InputGlyph Make(RectTransform parent,TMP_FontAsset font,GuidanceLayer layer)
        {
            var g=new GameObject("输入图标",typeof(RectTransform)).AddComponent<InputGlyph>();
            g.transform.SetParent(parent,false);g.rectTransform.anchorMin=g.rectTransform.anchorMax=new Vector2(0,.5f);
            g.rectTransform.pivot=new Vector2(0,.5f);g.raycastTarget=false;g.color=Color.white;
            // The icon uses the same UI queue and masking rules as the other prompt elements.
            layer.Background(g);
            for(int i=0;i<4;i++)
            {
                var mark=new GameObject("键帽字符",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                mark.transform.SetParent(g.transform,false);mark.font=font;mark.color=new Color(.97f,.96f,.88f);
                mark.alignment=TextAlignmentOptions.Center;mark.enableWordWrapping=false;mark.raycastTarget=false;
                mark.fontStyle=FontStyles.Bold;mark.gameObject.SetActive(false);layer.Text(mark);g.marks[i]=mark;
            }
            g.gameObject.SetActive(false);return g;
        }
        internal void Show(InputSymbol value,float left,float y=0)
        {
            rectTransform.anchoredPosition=new Vector2(left,y);
            if(symbol==value)return;
            symbol=value;gameObject.SetActive(value!=InputSymbol.None);rectTransform.sizeDelta=new Vector2(Span,44);
            bool walk=value==InputSymbol.Walk;
            bool key=walk||value==InputSymbol.E||value==InputSymbol.Q||value==InputSymbol.G;
            for(int i=0;i<4;i++)
            {
                var text=marks[i];bool on=key&&(walk||i==0);text.gameObject.SetActive(on);if(!on)continue;
                float x=walk?(i==0||i==2?34:i==1?12:56):17;
                float cy=walk?(i==0?10:-10):0;
                text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(0,.5f);
                text.rectTransform.anchoredPosition=new Vector2(x,cy+.8f);text.rectTransform.sizeDelta=walk?new Vector2(22,23):new Vector2(31,36);
                text.fontSize=walk?13:18;text.text=walk?"WASD"[i].ToString():value.ToString();
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(symbol==InputSymbol.None)return;
            if(symbol==InputSymbol.Walk)
            {
                Key(vh,34,10,20,18);Key(vh,12,-10,20,18);Key(vh,34,-10,20,18);Key(vh,56,-10,20,18);return;
            }
            if(symbol==InputSymbol.E||symbol==InputSymbol.Q||symbol==InputSymbol.G){Key(vh,17,0,28,28);return;}
            float cx=17;
            Round(vh,cx-11,-17,22,34,10,Outline);
            Round(vh,cx-9.2f,-15.2f,18.4f,30.4f,8.7f,Shell);
            if(symbol==InputSymbol.Left||symbol==InputSymbol.HoldLeft||symbol==InputSymbol.Right||symbol==InputSymbol.Release)
            {
                bool right=symbol==InputSymbol.Right;
                float sign=right?1:-1;
                Vector2 origin=new Vector2(cx+sign*.9f,-.5f);
                Vector2 last=new Vector2(cx+sign*9.1f,-.5f);
                for(int i=0;i<=9;i++)
                {
                    float a=Mathf.PI*.5f*i/9;var next=new Vector2(cx+sign*(.9f+8.2f*Mathf.Cos(a)),7+8*Mathf.Sin(a));
                    Tri(vh,origin,last,next,Active);last=next;
                }
            }
            Round(vh,cx-.65f,.5f,1.3f,14,0,Outline);
            Round(vh,cx-2.3f,2,4.6f,9,2.2f,symbol==InputSymbol.Middle||symbol==InputSymbol.Wheel?Active:Outline);
            Round(vh,cx-1.1f,3,2.2f,7,1,symbol==InputSymbol.Middle||symbol==InputSymbol.Wheel?Active:Shell);
            if(symbol==InputSymbol.HoldLeft){Round(vh,cx-4.2f,-10,8.4f,1.7f,.8f,Active);Round(vh,cx-4.2f,-7,8.4f,1.7f,.8f,Active);}
            if(symbol==InputSymbol.Wheel){Tri(vh,new Vector2(29,6),new Vector2(33,6),new Vector2(31,10),Active);Tri(vh,new Vector2(29,0),new Vector2(33,0),new Vector2(31,-4),Active);}
        }
        static void Key(VertexHelper v,float x,float y,float w,float h)
        {
            Round(v,x-w/2,y-h/2-1,w,h+2,3.6f,Shadow);Round(v,x-w/2,y-h/2,w,h,3.5f,Outline);
            Round(v,x-w/2+1.5f,y-h/2+1.5f,w-3,h-3,2.1f,Shell);
        }
        static void Tri(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color32 ink)
        {
            int n=vh.currentVertCount;vh.AddVert(a,ink,Vector2.zero);vh.AddVert(b,ink,Vector2.zero);vh.AddVert(c,ink,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
        }
        static void Round(VertexHelper vh,float x,float y,float w,float h,float r,Color32 ink)
        {
            var mid=new Vector2(x+w/2,y+h/2);
            Vector2 Edge(int i)
            {
                int corner=(i/7)%4;float angle=(corner*90+i%7*15)*Mathf.Deg2Rad;
                return new Vector2(x+(corner==0||corner==3?w-r:r)+r*Mathf.Cos(angle),y+(corner<2?h-r:r)+r*Mathf.Sin(angle));
            }
            var a=Edge(0);
            for(int i=1;i<=28;i++){var b=Edge(i);Tri(vh,mid,b,a,ink);a=b;}
        }
    }
}
