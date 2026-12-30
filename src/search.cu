#include <cuda_runtime.h>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <chrono>
#include <algorithm>
#include <cstring>
using U=unsigned;
using L=unsigned long long;
#define CUDA(x) do {auto e=(x);if(e){fprintf(stderr,"%s: %s\n",#x,cudaGetErrorString(e));exit(1);}}while(0)
__constant__ uint2 lim[100];
__constant__ int orderIdx[100];
__device__ __forceinline__ bool accept(U x,int k){
    auto r=lim[k];return (x>>9)-r.x<r.y;
}
__global__ void run(uint4* state,U first,U count,int window,U* result,int last){
    int id=blockIdx.x*blockDim.x+threadIdx.x;
    if(id>=count)return;
    int stride=blockDim.x*gridDim.x;
    auto s=state+id;
    U x=first+id;
    uint4 c={},d={};
    #pragma unroll 1
    for(int i=0;i<156;i++){
        uint4 v;
        v.x=x;
        v.y=x=1812433253u*(x^(x>>30))+4*i+1;
        v.z=x=1812433253u*(x^(x>>30))+4*i+2;
        v.w=x=1812433253u*(x^(x>>30))+4*i+3;
        x=1812433253u*(x^(x>>30))+4*i+4;
        if(!i && !(__popc((v.x&1)^(v.w&0x13c9e684))&1))v.x^=1;
        s[i*stride]=v;c=d;d=v;
    }
    int j=0;
    for(int pos=0;pos<window+last;pos+=4){
        uint4 a=s[j*stride],b=s[(j<34?j+122:j-34)*stride];
        uint4 v;
        v.x=a.x^(a.x<<8)^__funnelshift_r(c.x,c.y,8)^((b.x>>11)&0xdfffffef)^(d.x<<18);
        v.y=a.y^__funnelshift_l(a.x,a.y,8)^__funnelshift_r(c.y,c.z,8)^((b.y>>11)&0xddfecb7f)^(d.y<<18);
        v.z=a.z^__funnelshift_l(a.y,a.z,8)^__funnelshift_r(c.z,c.w,8)^((b.z>>11)&0xbffaffff)^(d.z<<18);
        v.w=a.w^__funnelshift_l(a.z,a.w,8)^(c.w>>8)^((b.w>>11)&0xbffffff6)^(d.w<<18);
        s[j*stride]=v;
        U flags=(accept(v.x,last)&accept(d.w,last-1)&accept(d.z,last-2)) |
            ((accept(v.y,last)&accept(v.x,last-1)&accept(d.w,last-2))<<1) |
            ((accept(v.z,last)&accept(v.y,last-1)&accept(v.x,last-2))<<2) |
            ((accept(v.w,last)&accept(v.z,last-1)&accept(v.y,last-2))<<3);
        if(flags){
            for(int lane=0;lane<4;lane++){
                if(!(flags&(1u<<lane)))continue;
                int start=pos+lane-last;
                if(start<0||start>=window)continue;
                int k=0;
                for(;k<=last;k++){
                    int q=orderIdx[k],p=j*4+lane-last+q;
                    if(p<0)p+=624;
                    auto vec=s[(p/4)*stride];
                    U word=(p&2)?((p&1)?vec.w:vec.z):((p&1)?vec.y:vec.x);
                    if(!accept(word,q))break;
                }
                if(k>last){
                    U n=atomicAdd(result,1u);
                    if(n<8){result[1+2*n]=first+id;result[2+2*n]=start;}
                }
            }
        }
        c=d;d=v;
        if(++j==156)j=0;
    }
}
// Prefer the compatible device with most SMs. Verify that its native
// kernel can actually load before announcing it to the UI.
static int selectGpu(){
    int count=0;
    CUDA(cudaGetDeviceCount(&count));
    int chosen=-1,best=-1;
    cudaDeviceProp gpu{};
    const char* reason="no supported GPU (sm_86, sm_89, sm_120)";
    for(int id=0;id<count;id++){
        cudaDeviceProp p{};
        auto err=cudaGetDeviceProperties(&p,id);
        if(err!=cudaSuccess){reason=cudaGetErrorString(err); continue;}
        int sm=10*p.major+p.minor;
        if((sm!=86&&sm!=89&&sm!=120)||
           p.multiProcessorCount<=best)continue;
        cudaFuncAttributes attr{};
        err=cudaSetDevice(id);
        if(err==cudaSuccess)err=cudaFuncGetAttributes(&attr,run);
        if(err!=cudaSuccess){reason=cudaGetErrorString(err);cudaGetLastError();continue;}
        if(attr.binaryVersion!=sm){reason="missing native kernel";continue;}
        chosen=id;best=p.multiProcessorCount;gpu=p;
    }
    if(chosen<0){fprintf(stderr,"%s\n",reason);exit(3);}
    CUDA(cudaSetDevice(chosen));
    cudaGetLastError();
    int batch=best>=60?16384:(best>=30?8192:4096);
    printf("device=%d sm=%d batch=%d name=%s\n",chosen,gpu.major*10+gpu.minor,batch,gpu.name);
    fflush(stdout);
    return batch;
}
int main(int argc,char** argv){
    if(argc==2&&!strcmp(argv[1],"--probe")){selectGpu();return 0;}
    if(argc!=6){puts("JarGPU --probe | limits.txt firstSeed count cursorCount auto|batchSize");return 2;}
    std::ifstream in(argv[1]);uint2 bounds[100]={};int idx[100]={},i=0;
    U l,h;
    while(in>>l){
        if(i>=100||!(in>>h)||l>=h||h>8388608)return 2;
        bounds[i]=make_uint2(l,h-l);idx[i]=i;
        i++;
    }
    if(!in.eof()||i<3)return 2;
    std::sort(idx,idx+i,[&](int a,int b){return bounds[a].y<bounds[b].y;});
    L first=strtoull(argv[2],0,10),count=strtoull(argv[3],0,10);
    int suggested=selectGpu();
    int window=atoi(argv[4]),batch=!strcmp(argv[5],"auto")?suggested:atoi(argv[5]);
    if(!count||first>=1ULL<<32||count>(1ULL<<32)-first||window<1||window>10000000||
       batch<128||batch%128||batch>262144||L(batch)*window>1000000000ULL)return 2;
    CUDA(cudaMemcpyToSymbol(lim,bounds,sizeof bounds));
    CUDA(cudaMemcpyToSymbol(orderIdx,idx,sizeof idx));
    uint4* mem;U* res;U hits[17]={};
    CUDA(cudaMalloc(&mem,size_t(batch)*156*sizeof(uint4)));
    CUDA(cudaMalloc(&res,sizeof hits));CUDA(cudaMemset(res,0,sizeof hits));
    auto t=std::chrono::steady_clock::now();
    for(L offset=0;offset<count;offset+=batch){
        U n=U(std::min(count-offset,L(batch)));
        run<<<(n+127)/128,128>>>(mem,U(first+offset),n,window,res,i-1);
        CUDA(cudaGetLastError());
        if(offset/batch%256==255){CUDA(cudaDeviceSynchronize());printf("progress %llu\n",(offset+n)*1000/count);fflush(stdout);}
    }
    CUDA(cudaMemcpy(hits,res,sizeof hits,cudaMemcpyDeviceToHost));
    double sec=std::chrono::duration<double>(std::chrono::steady_clock::now()-t).count();
    printf("first=%llu count=%llu window=%d batch=%d seconds=%.5f projected_full_min=%.2f hits=%u\n",
           first,count,window,batch,sec,sec*4294967296./count/60,hits[0]);
    for(U i=0;i<hits[0]&&i<8;i++)printf("seed=%u cursor=%u\n",hits[1+2*i],hits[2+2*i]);
    CUDA(cudaFree(mem));CUDA(cudaFree(res));
}
