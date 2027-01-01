#if UNITY_STANDALONE_WIN
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phase = UnityEngine.InputSystem.TouchPhase;

public sealed partial class Chennai {
    // Exercise the real Input System and IMGUI pass, including release-to-select.
    IEnumerator TestThumbControls(string folder){
        Directory.CreateDirectory(folder);
        testingTouch=true;
        var screen=InputSystem.AddDevice<Touchscreen>();
        float w=Screen.width/PadScale,h=Screen.height/PadScale;
        void Send(int id,Phase phase,Vector2 p){
            InputSystem.QueueStateEvent(screen,new TouchState{
                touchId=id,phase=phase,position=new Vector2(p.x,h-p.y)*PadScale
            });
        }
        IEnumerator Press(float x,float y){
            Send(1,Phase.Began,new Vector2(x,y));
            yield return null;
            Send(1,Phase.Ended,new Vector2(x,y));
            yield return null;
            yield return null;
        }
        int failures=0;
        IEnumerator Check(string step,bool ok){
            if(!ok)failures++;
            Debug.Log($"TOUCH {step} {ok} map={map} selection={selection} menu={menuOpen} speed={velocity}");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,step+".png"));
            yield return null;
            yield return null;
        }
        yield return null;
        yield return Check("hud",mode==Mode.Drive);
        yield return Press(110,120);
        yield return Check("map",map);
        yield return Press(195,228);
        yield return Check("place",selection>=0);
        yield return Press(w/2+135,h/2+45);
        yield return Check("spawn",!map&&selection<0);
        yield return Press(w-92,70);
        yield return Check("menu",menuOpen);
        yield return Press(w/2-224,h/2-85);
        yield return Check("guide",map&&!menuOpen);
        yield return Press(w-95,50);
        yield return Check("close",!map);
        Send(1,Phase.Began,ThumbPad(Gas,w,h).center);
        Send(2,Phase.Began,ThumbPad(Right,w,h).center);
        yield return new WaitForSecondsRealtime(.8f);
        yield return Check("drive",Down(Gas)&&Down(Right)&&velocity>0);
        Send(1,Phase.Ended,ThumbPad(Gas,w,h).center);
        Send(2,Phase.Ended,ThumbPad(Right,w,h).center);
        yield return null;
        yield return Check("release",!Down(Gas)&&!Down(Right));
        Debug.Log("TOUCH FAILURES "+failures);
        Application.Quit(failures);
    }
}
#endif
