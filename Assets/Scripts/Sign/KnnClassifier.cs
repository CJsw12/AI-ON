using System;
using System.Collections.Generic;
public sealed class KnnClassifier
{
    public sealed class Sample { public readonly float[] Features; public readonly int Label; public Sample(float[] features, int label) { if(features==null) throw new ArgumentException("특징이 없습니다."); Features=(float[])features.Clone(); Label=label; } }
    public sealed class Result { public int FirstLabel=-1, SecondLabel=-1; public float FirstScore, SecondScore, NearestDistance=float.PositiveInfinity, FirstLabelDistance=float.PositiveInfinity; public float[] LabelScores; public int[] LabelVotes; public bool Rejected=true, IsOther; public int PredictedLabel { get { return Rejected ? SignVote.Unknown : FirstLabel; } } }
    readonly float[] flatFeatures;
    readonly int[] sampleLabels;
    readonly int sampleCount, k, minVoteMargin, featureCount;
    readonly SignLabels labels;
    readonly float maxDistance;
    readonly double[] sampleSqDist, topSq, minSqByLabel;

    public KnnClassifier(IEnumerable<Sample> samples, SignLabels labels, int k=5, float maxDistance=float.PositiveInfinity, int minVoteMargin=1) {
        if(samples==null||labels==null||k<1||float.IsNaN(maxDistance)||maxDistance<0||minVoteMargin<0) throw new ArgumentException("분류기 설정이 잘못되었습니다.");
        this.labels=labels; this.k=k; this.maxDistance=maxDistance; this.minVoteMargin=minVoteMargin;
        var list = new List<Sample>();
        int length=-1;
        foreach(var s in samples) {
            if(s==null||s.Label<0||s.Label>=labels.Count||s.Features==null||s.Features.Length==0||(length>=0&&s.Features.Length!=length)) throw new ArgumentException("학습 표본이 잘못되었습니다.");
            foreach(float v in s.Features) if(float.IsNaN(v)||float.IsInfinity(v)) throw new ArgumentException("학습 특징이 유한하지 않습니다.");
            length=s.Features.Length;
            list.Add(s);
        }
        featureCount=length;
        sampleCount=list.Count;
        if(sampleCount>0) {
            flatFeatures=new float[sampleCount*featureCount];
            sampleLabels=new int[sampleCount];
            for(int i=0;i<sampleCount;i++) {
                Array.Copy(list[i].Features, 0, flatFeatures, i*featureCount, featureCount);
                sampleLabels[i]=list[i].Label;
            }
            sampleSqDist=new double[sampleCount];
            topSq=new double[Math.Min(k, sampleCount)];
            minSqByLabel=new double[labels.Count];
        }
    }

    public Result Classify(float[] features) {
        var r=new Result { LabelScores = new float[labels.Count] };
        if(sampleCount==0||features==null||features.Length==0||features.Length!=featureCount) return r;
        foreach(float v in features) if(float.IsNaN(v)||float.IsInfinity(v)) return r;

        int kActual=topSq.Length;
        int topCount=0;
        for(int i=0;i<sampleCount;i++) {
            int offset=i*featureCount;
            double d=0;
            for(int j=0;j<featureCount;j++) {
                double diff=(double)features[j]-flatFeatures[offset+j];
                d+=diff*diff;
            }
            sampleSqDist[i]=d;
            if(topCount<kActual) {
                int pos=topCount++;
                while(pos>0&&topSq[pos-1]>d) { topSq[pos]=topSq[pos-1]; pos--; }
                topSq[pos]=d;
            } else if(d<topSq[kActual-1]) {
                int pos=kActual-1;
                while(pos>0&&topSq[pos-1]>d) { topSq[pos]=topSq[pos-1]; pos--; }
                topSq[pos]=d;
            }
        }

        double cutoff=Math.Sqrt(topSq[kActual-1]);
        double limit=cutoff+1e-9;
        double limitSq=limit*limit+1e-12;

        var votes=new int[labels.Count];
        r.LabelVotes=votes;
        for(int i=0;i<minSqByLabel.Length;i++) minSqByLabel[i]=double.PositiveInfinity;
        int count=0;
        double nearestSq=double.PositiveInfinity;

        for(int i=0;i<sampleCount;i++) {
            double dSq=sampleSqDist[i];
            if(dSq>limitSq) continue;
            if(Math.Sqrt(dSq)-cutoff>1e-9) continue;
            int lbl=sampleLabels[i];
            votes[lbl]++;
            count++;
            if(dSq<minSqByLabel[lbl]) minSqByLabel[lbl]=dSq;
            if(dSq<nearestSq) nearestSq=dSq;
        }
        if(count==0) return r;

        for(int i=0;i<votes.Length;i++) r.LabelScores[i]=(float)votes[i]/count;
        for(int i=0;i<votes.Length;i++) if(votes[i]>0) {
            if(r.FirstLabel<0||votes[i]>votes[r.FirstLabel]) { r.SecondLabel=r.FirstLabel; r.FirstLabel=i; }
            else if(r.SecondLabel<0||votes[i]>votes[r.SecondLabel]) r.SecondLabel=i;
        }
        int second=r.SecondLabel<0?0:votes[r.SecondLabel];
        r.FirstScore=(float)votes[r.FirstLabel]/count;
        r.SecondScore=(float)second/count;
        r.NearestDistance=(float)Math.Sqrt(nearestSq);
        r.FirstLabelDistance=(float)Math.Sqrt(minSqByLabel[r.FirstLabel]);
        r.IsOther=labels[r.FirstLabel]==SignLabels.Other;
        int margin=votes[r.FirstLabel]-second;
        r.Rejected=r.IsOther || r.FirstLabelDistance>maxDistance || margin==0 || margin<minVoteMargin;
        return r;
    }
}
