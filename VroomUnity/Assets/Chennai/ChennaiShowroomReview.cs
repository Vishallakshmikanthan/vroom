using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class Chennai {
    // Standalone review of the shipped map data, meshes and colliders.
    IEnumerator ReviewShowrooms(string folder){
        review=true;tour=false;hidden=true;SetCursor();
        Directory.CreateDirectory(folder);
        int failed=0,checkedSpans=0,dealers=0;
        void Check(bool ok,string label){
            if(ok)return;
            Debug.LogError("SHOWROOM REVIEW FAILED "+label);
            failed++;
        }
        void View(Vector3 eye,Vector3 focus){
            player=eye;mode=Mode.Fly;
            var angles=Quaternion.LookRotation(focus-eye).eulerAngles;
            yaw=angles.y;pitch=Mathf.DeltaAngle(0,angles.x);
            Stream(eye,true);CameraPose();Physics.SyncTransforms();
        }
        foreach(var hall in terminals.Values){
            var center=V(hall.x,hall.z)+Forward(159)*hall.front;
            View(center+Forward(159)*55+U*24,center+U*10);
            yield return null;
            CaptureReviewFrame(folder,"Terminal"+hall.number);
            if(hall.number==2){
                // Across both departure ramp forks, using normal car collision
                // and height sampling, including the downhill approach.
                mode=Mode.Drive;yaw=69.3f;orbit=0;
                player=center+Forward(159)*9.12f-Forward(69)*130;
                var dir=Forward(yaw);
                player.y=DeckHeight(player,dir,true);
                var start=player;
                for(int i=0;i<340;i++){
                    Move(dir*.5f);
                    if(i==75){
                        CameraPose();yield return null;
                        CaptureReviewFrame(folder,"DepartureDrive");
                    }
                }
                Check(player.y>11&&Vector3.Dot(player-start,dir)>169,"T2 drive "+player);
                Debug.Log($"T2 drive {Vector3.Dot(player-start,dir):F1} m elevation {start.y:F2} to {player.y:F2}");
            }
            foreach(var list in deckTiles.Values)foreach(var s in list){
                var m=(s.a+s.b)*.5f;
                if(Flat(m-center).sqrMagnitude>130*130||m.y<2)continue;
                checkedSpans++;
                var offset=Vector3.Cross(U,s.b-s.a).normalized*(s.half-.33f);
                for(int k=-1;k<=1;k++){
                    var h=U*1.1f+offset*k;
                    if(Physics.Linecast(s.a+h,s.b+h,out var hit))
                        Check(hit.collider.name!="Meenambakkam airfield","terminal wall at "+hit.point);
                }
            }
        }
        Check(checkedSpans>50,"departure deck coverage");
        var lot=V(9112,6027,.04f);
        foreach(var model in new[]{"Bus","Auto"}){
            var t=Model(model,lot,-24);
            View(lot+(model=="Bus"?V(5,10,2.65f):V(1.9f,3.4f,1.48f)),lot+U*(model=="Bus"?1.44f:.87f));
            yield return null;
            CaptureReviewFrame(folder,model);
            Destroy(t.gameObject);
        }
        var fleet=new HashSet<string>();
        foreach(var item in imports){
            if(item.offset>=0||!fleet.Add(item.mesh))continue;
            string key=item.mesh.Substring("Dealer-".Length);
            var size=models["Traffic-"+key].bounds.extents;
            Check(size.x<1.16f&&size.z<2.56f,key+" bounds "+size);
            foreach(var name in new[]{item.mesh,"Traffic-"+key}){
                var t=Model(name,lot,-18);
                ApplyBodyTexture(t.GetComponent<Renderer>(),name);
                View(lot+V(2.3f,5.25f,1.84f),lot+U*.76f);
                yield return null;
                CaptureReviewFrame(folder,name);
                Destroy(t.gameObject);
            }
        }
        Check(fleet.Count==9,"catalogue traffic models "+fleet.Count);
        var moving=new HashSet<string>();
        foreach(var (id,name) in new[]{(432,"Pallavaram"),(218,"Bazaar"),(6,"Tambaram")}){
            Arrive(id,true);
            for(int i=0;i<10;i++){Transit(.04f);CameraPose();yield return null;}
            foreach(var v in traffic)
                if(v.vehicleSize.x>0&&v.active&&v.running>0)moving.Add(v.body.name);
            CaptureReviewFrame(folder,name);
        }
        Check(moving.Count>=20,"moving catalogue models "+moving.Count);
        Debug.Log("MOVING CATALOGUE "+string.Join(", ",moving));
        query="amazon wtc";Search();
        if(found.Count>0){
            int id=found[0];
            var site=Workplace(spots[id]);
            if(site!=null){
                VisitWorkplace(id,site);
                for(int j=0;j<18;j++){CameraPose();yield return null;}
                CaptureReviewFrame(folder,"WTC");
            }
        }
        var brands=new HashSet<string>();
        for(int id=0;id<pinID;id++){
            var p=spots[id];
            bool dealer=IsDealer(p);
            if(!dealer&&p.source is not ("n4241530290" or "n9980882522" or "n3450053562" or "n3800583777"))continue;
            query=dealer?p.dealer:p.name;Search();
            Check(found.Contains(id),p.source+" lookup "+query);
            Check(PlaceEntry(id,out var entry),p.source+" doorway");
            StreetView(id);
            for(int j=0;j<7;j++){CameraPose();yield return null;}
            CaptureReviewFrame(folder,p.source);
            if(!dealer)continue;
            dealers++;
            int streetCars=0;
            var windows=new HashSet<string>();
            foreach(var go in live.Values)if(go)foreach(Transform t in go.transform){
                if((t.position-V(p.fx,p.fz)).sqrMagnitude>p.span*p.span+36)continue;
                if(t.TryGetComponent<MeshFilter>(out var m)&&m.sharedMesh){
                    windows.Add(m.sharedMesh.name);
                    if(m.sharedMesh.name==ExhibitMesh(p.dealer,0)||m.sharedMesh.name==ExhibitMesh(p.dealer,1))streetCars++;
                }
            }
            for(int j=0;j<2;j++)
                Check(windows.Contains(ExhibitMesh(p.dealer,j)),p.source+" missing window "+j);
            Check(streetCars>=2,p.source+" window vehicles "+streetCars);
            Check(entry.use==Space.Dealer,p.source+" interior");
            if(entry.use!=Space.Dealer)continue;
            OpenInterior(entry);yield return null;
            var exhibits=new List<string>();
            foreach(var filter in room.GetComponentsInChildren<MeshFilter>())
                if(filter.sharedMesh)exhibits.Add(filter.sharedMesh.name);
            for(int j=0;j<3;j++)
                Check(exhibits.Remove(ExhibitMesh(p.dealer,j)),p.source+" missing stand "+j);
            Check(SellsCars(p)==exhibits.Contains("Dealer-Covered"),p.source+" delivery collection");
            if(brands.Add(p.dealer))CaptureReviewFrame(folder,p.dealer);
            CloseInterior();yield return null;
        }
        Check(dealers>=47&&brands.Count>=15,"dealer count");
        Debug.Log($"SHOWROOM REVIEW COMPLETE dealers={dealers} brands={brands.Count} spans={checkedSpans} errors={failed}");
        Application.Quit(failed==0?0:1);
    }
}
