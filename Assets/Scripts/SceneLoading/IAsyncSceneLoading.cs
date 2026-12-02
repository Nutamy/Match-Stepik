using System;
using Cysharp.Threading.Tasks;

namespace SceneLoading
{
    public interface IAsyncSceneLoading
    {
        UniTask LoadAsync(string sceneName);
        UniTask UnLoadAsync(string sceneName);
        bool IsLoaded(string sceneName);
        void LoadingDone(bool value);
        UniTask ReturnToMenuAfterError(Exception error);
    }
}
