using Animal;
using Rules;
using Store;
using UnityEngine;

namespace UI
{
    // 메인 메뉴 씬: Presenter를 만들고 씬을 나갈 때 정리 (MainMenuView와 같은 오브젝트에 붙임)
    public class MainMenuInstaller : MonoBehaviour
    {
        [SerializeField] private MainMenuView view;                 // 비우면 같은 오브젝트에서 찾음

        [Header("룰 북")]
        [SerializeField] private RuleBookView ruleBook;
        [SerializeField] private RoundRuleSettings rules;
        [SerializeField] private StoreSettings store;
        [SerializeField] private AnimalData[] animals;              // 도감에 보일 순서대로

        private MainMenuPresenter presenter;
        private RuleBookPresenter ruleBookPresenter;

        private void Start()                                        // 전역 UI가 Awake에서 준비된 뒤
        {
            if (view == null) view = GetComponent<MainMenuView>();
            if (ruleBook != null && rules != null && store != null)
                ruleBookPresenter = new RuleBookPresenter(ruleBook, rules, store, animals);
            System.Func<bool> closeOverlay = null;
            if (ruleBookPresenter != null) closeOverlay = ruleBookPresenter.TryCloseDetail;
            if (view != null) presenter = new MainMenuPresenter(view, GlobalUiInstaller.Instance, closeOverlay);
        }

        private void OnDestroy()
        {
            presenter?.Dispose();
            ruleBookPresenter?.Dispose();
        }
    }
}
