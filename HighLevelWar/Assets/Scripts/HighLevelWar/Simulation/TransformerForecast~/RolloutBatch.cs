// Compiled for the Windows inference process, outside Unity. The simulator owns
// rules and FP16 observations. This module translates them into the CUDA graph ABI.
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Crown.Training
{
    public static class Batch
    {
        const int Features=40, Radius=10, Window=21, RowBytes=80;
        const int ChoiceBytes=24, EffectBytes=76;

        // Reuse the largest buffers per inference thread. No simulator or tensor
        // addresses are retained across calls. Prepare -> Layout -> Fill is synchronous.
        [ThreadStatic] static Lane[] lanes;
        [ThreadStatic] static int count;
        [ThreadStatic] static byte[] packet, output;
        // Layout is an array of int32 values from ManagedBatch.layout:
        // stride, row/option/effect capacities, dynamic capacity, first bank slot,
        // then byte offsets within each lane in ManagedBatch.fields order.
        [ThreadStatic] static int[] layout;

        static void Need(bool ok)
        {
            if (!ok) throw new InvalidDataException("Invalid batch input");
        }

        static void Grow<T>(ref T[] array, int required)
        {
            if (array == null || array.Length < required)
                array = new T[Math.Max(32, required)];
        }

        struct Reader
        {
            public int position, end;
            public int Take(int bytes)
            {
                Need(bytes >= 0 && bytes <= end-position);
                int start=position;
                position+=bytes;
                return start;
            }
            public int Next() { return BitConverter.ToInt32(packet, Take(4)); }
            public int Size()
            {
                int n=Next();
                Need(n>=0 && n<=end-position);
                return n;
            }
        }

        // Round the original double forecasts directly to half (nearest even).
        static short Half(double x)
        {
            long bits=BitConverter.DoubleToInt64Bits(x);
            int sign=(int)((bits>>48)&32768);
            int exponent=(int)((bits>>52)&2047)-1023;
            if (exponent < -25) return (short)sign;
            Need(exponent<=15);
            long mantissa=(bits&0xfffffffffffffL)|(1L<<52);
            int shift=42+Math.Max(0,-14-exponent);
            int rounded=(int)((mantissa+(1L<<(shift-1))-1+((mantissa>>shift)&1))>>shift);
            return (short)(sign | (Math.Max(0,exponent+14)*1024+rounded));
        }

        struct Unit
        {
            public int id, side, width, height, names, rows, cell, data, index;
        }

        sealed class Lane
        {
            public int rows, options, effects, tiles, groups;
            public bool board, sampled;
            public float logp;
            int width, height, side, unitCount, left, right, top, bottom, query;
            Unit[] units;
            int[] tokens, lookup, choices, outcomes, references;
            short[] features, geometry, forecasts;
            byte[] selectable;
            int referenceCount;

            public void Read(ref Reader r)
            {
                int type=r.Next();
                Need(type>=0 && type<=2);
                board=type==0;
                sampled=r.Next()!=0;
                logp=BitConverter.ToSingle(packet,r.Take(4));
                width=r.Next(); height=r.Next(); side=r.Next();
                Need(width>0 && width<=512 && height>0 && height<=512 && (side==0 || side==1));
                unitCount=r.Size();
                Need(unitCount<=width*height);
                Grow(ref units,unitCount);
                int total=0;
                for(int i=0;i<unitCount;i++)
                {
                    Unit u=new Unit();
                    u.id=r.Next(); u.side=r.Next(); u.width=r.Next(); u.height=r.Next();
                    u.rows=r.Size(); u.names=r.Take(u.rows*4);
                    Need(u.rows>0 && u.id>0 && (i==0 || units[i-1].id<u.id));
                    units[i]=u;
                    total+=u.rows;
                }
                for(int i=0;i<unitCount;i++)
                {
                    Need(units[i].id==r.Next());
                    int cell=r.Next();
                    Need(cell>=0 && cell<width*height);
                    units[i].cell=cell;
                }
                for(int i=0;i<unitCount;i++) units[i].data=r.Take(units[i].rows*RowBytes);
                Grow(ref tokens,4*total);
                Grow(ref features,Features*total);
                if(board) Board(ref r);
                else Local(ref r,type==2);
            }

            int Find(int id)
            {
                for(int i=0;i<unitCount;i++) if(units[i].id==id) return i;
                throw new InvalidDataException("Unknown action target");
            }

            void Token(Unit u,int row,int local,int parent,int cx,int cy)
            {
                tokens[4*row]=BitConverter.ToInt32(packet,u.names+4*local);
                tokens[4*row+1]=parent;
                tokens[4*row+2]=u.cell%width-cx;
                tokens[4*row+3]=u.cell/width-cy;
                Buffer.BlockCopy(packet,u.data+local*RowBytes,features,row*RowBytes,RowBytes);
                if(side==1) features[row*Features]^=unchecked((short)0x8000);
            }

            void Board(ref Reader r)
            {
                rows=unitCount; effects=tiles=0;
                Grow(ref choices,unitCount+1);
                Grow(ref selectable,unitCount+1);
                Array.Clear(selectable,0,unitCount+1);
                choices[0]=-1; selectable[0]=(byte)r.Next();
                options=1;
                for(int i=0;i<unitCount;i++)
                {
                    Unit u=units[i];
                    Token(u,i,0,u.cell,width/2,height/2);
                    units[i].index=-1;
                    if(u.side!=side) continue;
                    units[i].index=options;
                    choices[options++]=width*height+i;
                }
                int selectableCount=r.Size();
                Need(selectableCount>0 || selectable[0]!=0);
                for(int i=0;i<selectableCount;i++)
                {
                    int slot=units[Find(r.Next())].index;
                    Need(slot>0);
                    selectable[slot]=1;
                }
                groups=options;
            }

            int Tile(int cell)
            {
                int x=cell%width, y=cell/width;
                return cell<0 || x<left || x>=right || y<top || y>=bottom ? -1 : (y-top)*(right-left)+x-left;
            }

            void Local(ref Reader r,bool destination)
            {
                int actor=Find(r.Next()), slot=r.Next();
                Unit a=units[actor];
                Need(a.side==side && slot>0);
                int x=a.cell%width, y=a.cell/width;
                left=Math.Max(0,x-Radius); top=Math.Max(0,y-Radius);
                right=Math.Min(width,x+Radius+1); bottom=Math.Min(height,y+Radius+1);
                int terrain=r.Take(width*height);
                tiles=(right-left)*(bottom-top);
                Grow(ref lookup,tiles+features.Length/Features);
                int t=0;
                for(int j=top;j<bottom;j++) for(int i=left;i<right;i++)
                {
                    int kind=packet[terrain+j*width+i];
                    Need(kind<16);
                    lookup[t++]=1+kind*Window*Window+(j-y+Radius)*Window+i-x+Radius;
                }
                options=r.Size(); effects=r.Size(); groups=r.Size();
                Need(options>0 && groups>0 && groups<=options);
                int nrefs=referenceCount=r.Size();
                Grow(ref references,nrefs);
                for(int i=0;i<unitCount;i++) units[i].index=-1;
                for(int i=0;i<nrefs;i++)
                {
                    int id=r.Next();
                    references[i]=id;
                    if(id>0) units[Find(id)].index=-2;
                }
                // Sort visible units by ID, then append only roots of remote victims.
                int dynamic=0;
                for(int pass=0;pass<2;pass++) for(int i=0;i<unitCount;i++)
                {
                    Unit u=units[i];
                    int ux=u.cell%width, uy=u.cell/width;
                    if(pass==0)
                    {
                        if(ux>=right || ux+u.width<=left || uy<top || uy-u.height+1>=bottom) continue;
                    }
                    else if(u.index!=-2) continue;
                    int root=tiles+dynamic;
                    units[i].index=root;
                    int length=pass==0 ? u.rows : 1;
                    for(int j=0;j<length;j++)
                        Token(u,dynamic++,j,j==0 ? Tile(u.cell) : root,x,y);
                }
                rows=tiles+dynamic;
                query=units[actor].index;
                Need(query>=tiles);
                for(int i=0;i<nrefs;i++)
                {
                    int key=references[i];
                    references[i]=key>0 ? units[Find(key)].index : ~key;
                    Need(references[i]>=-1 && references[i]<rows);
                }
                Grow(ref choices,6*options); Grow(ref geometry,8*options);
                Grow(ref outcomes,3*effects); Grow(ref forecasts,8*effects);
                if(destination) Destinations(ref r,slot,a,x,y);
                else Actions(ref r,slot,a);
            }

            int Reference(int index)
            {
                Need(index>=0 && index<referenceCount);
                return references[index];
            }

            void Actions(ref Reader r,int slot,Unit actor)
            {
                for(int i=0;i<options;i++)
                {
                    int p=r.Take(ChoiceBytes), c=6*i;
                    int mode=BitConverter.ToInt16(packet,p+6);
                    choices[c]=slot;
                    choices[c+1]=BitConverter.ToInt16(packet,p+2);
                    choices[c+2]=BitConverter.ToInt16(packet,p+4);
                    choices[c+3]=mode==0 ? -1 : query+mode;
                    choices[c+4]=Reference(BitConverter.ToInt16(packet,p+8));
                    choices[c+5]=BitConverter.ToInt16(packet,p+10);
                    Need(mode>=0 && mode<actor.rows && choices[c+1]>=0 && choices[c+1]<groups &&
                         choices[c+2]>0 && choices[c+2]<=5 && choices[c+5]>=-1 && choices[c+5]<tiles);
                    for(int j=0;j<8;j++) geometry[8*i+j]=Half((sbyte)packet[p+16+j]/(double)Radius);
                }
                for(int i=0;i<effects;i++)
                {
                    int p=r.Take(EffectBytes), c=3*i;
                    outcomes[c]=BitConverter.ToInt32(packet,p);
                    outcomes[c+1]=query+BitConverter.ToInt32(packet,p+4);
                    outcomes[c+2]=Reference(BitConverter.ToInt32(packet,p+8));
                    Need(outcomes[c]>=0 && outcomes[c]<options && outcomes[c+1]>query &&
                         outcomes[c+1]<query+actor.rows && outcomes[c+2]>=tiles);
                    for(int j=0;j<8;j++) forecasts[8*i+j]=Half(BitConverter.ToDouble(packet,p+12+8*j));
                }
            }

            void Destinations(ref Reader r,int slot,Unit actor,int x,int y)
            {
                int mode=r.Next(), source=r.Next(), sx=source%width, sy=source/width;
                Need(effects==0 && mode>0 && mode<actor.rows && source>=0 && source<width*height);
                for(int i=0;i<options;i++)
                {
                    int point=r.Next(), dx=point%width, dy=point/width, c=6*i, g=8*i;
                    Need(point>=0 && point<width*height);
                    choices[c]=slot; choices[c+1]=0; choices[c+2]=5;
                    choices[c+3]=query+mode; choices[c+4]=Tile(point); choices[c+5]=Tile(source);
                    geometry[g]=Half((sx-x)/10.0); geometry[g+1]=Half((sy-y)/10.0);
                    geometry[g+2]=Half((dx-x)/10.0); geometry[g+3]=Half((dy-y)/10.0);
                    geometry[g+4]=Half((dx-sx)/10.0); geometry[g+5]=Half((dy-sy)/10.0);
                    geometry[g+6]=Half(choices[c+5]>=0 ? 1 : 0);
                    geometry[g+7]=Half(choices[c+4]>=0 ? 1 : 0);
                }
            }

            public void Write(int lane)
            {
                int stride=layout[0], start=lane*stride;
                int dynamic=rows-tiles;
                Need(rows<=layout[1] && options<=layout[2] && effects<=layout[3] &&
                     (board ? layout[4]==0 : dynamic<=layout[4]));
                if(!board)
                {
                    int bank=layout[5]+layout[4]*lane;
                    for(int i=0;i<dynamic;i++) lookup[tiles+i]=bank+i;
                    for(int i=0;i<dynamic;i++)
                    {
                        int p=tokens[4*i+1];
                        tokens[4*i+1]=p<0 ? 0 : lookup[p];
                    }
                }
                Put(start,6,tokens,16*dynamic);
                Put(start,7,features,RowBytes*dynamic);
                output[start+layout[8]]=(byte)(sampled ? 1 : 0);
                if(board)
                {
                    Int(start+layout[9],width*height+rows);
                    Put(start,10,choices,4*options);
                    Put(start,11,selectable,options);
                    for(int j=0;j<options;j++) output[start+layout[12]+j]=1;
                }
                else
                {
                    Put(start,13,lookup,4*rows);
                    Int(start+layout[14],query);
                    Put(start,15,choices,24*options);
                    Put(start,16,geometry,16*options);
                    for(int j=0;j<options;j++) output[start+layout[17]+j]=1;
                    Put(start,18,outcomes,12*effects);
                    Put(start,19,forecasts,16*effects);
                    Buffer.BlockCopy(BitConverter.GetBytes(logp),0,output,start+layout[20],4);
                }
            }
        }

        static void Put(int start,int field,Array source,int size)
        {
            int offset=layout[field];
            Need(offset>=0 && size<=layout[0]-offset);
            Buffer.BlockCopy(source,0,output,start+offset,size);
        }

        static void Int(int offset,int value)
        {
            for(int j=0;j<4;j++) output[offset+j]=(byte)(value>>(8*j));
        }

        // Keep the reverse P/Invoke delegates rooted for the lifetime of the CLR.
        // An unmanaged address alone does not keep a managed delegate alive.
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int Entry(IntPtr buffer,int size);
        static readonly Entry[] entries={Prepare, Layout, Fill, Upload};

        public static int Bind(IntPtr buffer,int size)
        {
            if(size!=entries.Length*IntPtr.Size) return -1;
            for(int i=0;i<entries.Length;i++)
                Marshal.WriteIntPtr(buffer,i*IntPtr.Size,Marshal.GetFunctionPointerForDelegate(entries[i]));
            return 0;
        }

        // One counted batch of length-prefixed lanes. Each lane starts with
        // stage/sampling/log-probability, dimensions and the ordered unit layout,
        // followed by the model frame and stage-specific action data. Return five
        // sizes per lane so PyTorch can select the graph before Fill writes it.
        static int Prepare(IntPtr buffer,int size)
        {
            count=0;
            try
            {
                Grow(ref packet,size);
                Marshal.Copy(buffer,packet,0,size);
                var reader=new Reader{end=size};
                int n=reader.Next();
                Need(n>0 && n<=1024 && size>=n*20);
                if(lanes==null || lanes.Length<n) Array.Resize(ref lanes,Math.Max(n,16));
                for(int i=0;i<n;i++)
                {
                    int length=reader.Size();
                    reader.end=reader.position+length;
                    Lane lane=lanes[i] ?? (lanes[i]=new Lane());
                    lane.Read(ref reader);
                    Need(reader.position==reader.end);
                    reader.end=size;
                    Marshal.WriteInt32(buffer,i*20,lane.rows);
                    Marshal.WriteInt32(buffer,i*20+4,lane.options);
                    Marshal.WriteInt32(buffer,i*20+8,lane.effects);
                    Marshal.WriteInt32(buffer,i*20+12,lane.tiles);
                    Marshal.WriteInt32(buffer,i*20+16,lane.groups);
                }
                Need(reader.position==size);
                count=n;
                return 0;
            }
            catch(Exception error) { Console.Error.WriteLine(error); return -1; }
        }

        static int Layout(IntPtr buffer,int size)
        {
            if(size!=21*4) return -1;
            if(layout==null) layout=new int[21];
            Marshal.Copy(buffer,layout,0,layout.Length);
            return 0;
        }

        static int Fill(IntPtr pinned,int size)
        {
            try
            {
                Need(count>0 && layout!=null && layout[0]>0 && count<=size/layout[0]);
                Grow(ref output,size);
                Array.Clear(output,0,size);
                for(int i=0;i<count;i++) lanes[i].Write(i);
                Marshal.Copy(output,0,pinned,size);
                return 0;
            }
            catch(Exception error) { Console.Error.WriteLine(error); return -1; }
            finally { count=0; }
        }

        // Use the exact CUDA runtime and current stream owned by PyTorch. During
        // graph capture this records the copy node. No independent CUDA context.
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        delegate int CopyAsync(IntPtr dst,IntPtr src,UIntPtr bytes,int kind,IntPtr stream);
        static CopyAsync copy;

        static int Upload(IntPtr buffer,int size)
        {
            try
            {
                if(size!=40) return -1;
                if(copy==null) copy=(CopyAsync)Marshal.GetDelegateForFunctionPointer(
                    Marshal.ReadIntPtr(buffer),typeof(CopyAsync));
                return copy(Marshal.ReadIntPtr(buffer,8),Marshal.ReadIntPtr(buffer,16),
                            (UIntPtr)(ulong)Marshal.ReadInt64(buffer,24),1,Marshal.ReadIntPtr(buffer,32));
            }
            catch(Exception error) { Console.Error.WriteLine(error); return -1; }
        }
    }
}
