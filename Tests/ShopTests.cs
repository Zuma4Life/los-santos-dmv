using System;
class ShopTests{
 static int checks;
 static void Expect(int a,int b){checks++;if(a!=b)throw new Exception(a+" vs "+b);}
 static void Main(){
  for(int bits=0;bits<32;bits++){
   var options=new bool[5];
   for(int i=0;i<5;i++)options[i]=(bits&(1<<i))!=0;
   for(int i=0;i<5;i++)foreach(int dir in new[]{-1,1}){
    int next=ShopLayout.NextCar(i,dir,options);
    Expect(bits==0?next:options[next]?i:-1,i);
    if(options[i])Expect(ShopLayout.NextCar(next,-dir,options),i);
   }
  }
  Expect(ShopLayout.Retry(0,421)?1:0,1);
  Expect(ShopLayout.Retry(379,456)?1:0,1);
  Expect(ShopLayout.Retry(380,440)?1:0,0);
  Expect(ShopLayout.Retry(30,457)?1:0,0);
  Expect(ShopLayout.Retry(30,420)?1:0,0);
  foreach(int w in new[]{1280,1536,1920,2560,3440}){
   int h=w==3440?1440:w*9/16;
   float scale=Math.Min(w/1600f,h/900f);
   foreach(bool practice in new[]{false,true})for(int row=0;row<ShopLayout.Rows(practice);row++){
    foreach(int x in new[]{10,215,363}){
     float u=((w-1600*scale)/2+(80+x)*scale)/w;
     float v=((h-900*scale)/2+(45+158+31*row+15)*scale)/h;
     Expect(ShopLayout.Hit((u-.5f)*w/scale+800-80,(v-.5f)*h/scale+450-45,practice),row);
    }
   }
  }
  Expect(ShopLayout.Hit(-1,158,true),-1);Expect(ShopLayout.Hit(380,160,true),-1);
  Expect(ShopLayout.Hit(15,157,true),-1);Expect(ShopLayout.Hit(15,313,false),-1);
  Expect(ShopLayout.Footer(1440,825),1);Expect(ShopLayout.Footer(1340,825),-1);
  Expect(ShopLayout.Footer(1450,800),0);
  foreach(int n in new[]{1,3,5}){Expect(ShopLayout.Cycle(0,-1,n),n-1);Expect(ShopLayout.Cycle(n-1,1,n),0);}
  Expect(ShopLayout.Rows(false),5);Expect(ShopLayout.Hit(10,312,false),4);
  Expect(ShopLayout.Rows(true),6);Expect(ShopLayout.Hit(10,313,true),5);
  Expect(ShopLayout.Hit(10,343,true),5);Expect(ShopLayout.Hit(10,344,true),-1);
  Expect(ShopLayout.Cycle(0,-1,6),5);Expect(ShopLayout.Cycle(5,1,6),0);
  for(int mode=0;mode<4;mode++){
   Expect(ShopLayout.Tutorial((mode&1)!=0,(mode&2)!=0),mode);
   Expect(ShopLayout.Cycle(ShopLayout.Cycle(mode,1,4),-1,4),mode);
  }
  Expect(ShopLayout.Footer(1260,820),-2);Expect(ShopLayout.Footer(1282,820),2);
  var gate=new ShopInput();
  for(int i=0;i<13;i++){
   int bit=1<<i;
   gate.Suspend();
   Expect(gate.Update(bit),0);Expect(gate.Update(0),0);Expect(gate.Update(bit),0);
   gate.Update(0);gate.Update(0);
   Expect(gate.Update(bit),bit);
   for(int frame=0;frame<12;frame++)Expect(gate.Update(bit),0);
   Expect(gate.Update(0),0);Expect(gate.Update(bit),bit);
  }
  Console.WriteLine(checks+" menu layout and navigation checks passed");
 }
}
