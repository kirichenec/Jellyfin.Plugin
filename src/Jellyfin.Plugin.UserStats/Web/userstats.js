(function () {
  if (window.__userStatsInitialized) {
    return;
  }
  window.__userStatsInitialized = true;

  const dictCache = {};
  let currentReport = null;
  let requestSeq = 0;

  const SETTINGS_KEY = 'userStats.settings';
  const DEFAULT_SETTINGS = {
    sortMode: {
      series: 'time',
      movies: 'time',
    },
  };

  function normalizeMode(mode) {
    return mode === 'plays' ? 'plays' : 'time';
  }

  function loadSettings() {
    try {
      const raw = localStorage.getItem(SETTINGS_KEY);
      const parsed = raw ? JSON.parse(raw) : null;
      const savedModes = parsed?.sortMode ? parsed.sortMode : {};
      return {
        sortMode: {
          series: normalizeMode(savedModes.series),
          movies: normalizeMode(savedModes.movies),
        },
      };
    } catch {
      return {
        sortMode: {
          series: DEFAULT_SETTINGS.sortMode.series,
          movies: DEFAULT_SETTINGS.sortMode.movies,
        },
      };
    }
  }

  function saveSettings(next) {
    try {
      localStorage.setItem(SETTINGS_KEY, JSON.stringify(next));
    } catch {
      // ignore storage errors
    }
  }

  const settings = loadSettings();

  function applyModeButtons(targetPage) {
    if (!targetPage) {
      return;
    }
    targetPage.querySelectorAll('.us-mode-buttons').forEach(function (group) {
      const category = group.dataset.target;
      const activeMode = normalizeMode(settings.sortMode[category]);
      group.querySelectorAll('button').forEach(function (btn) {
        const isActive = btn.dataset.mode === activeMode;
        btn.classList.toggle('button-submit', isActive);
        btn.classList.toggle('button-cancel', !isActive);
      });
    });
  }

  function getActivePage() {
    const pages = document.querySelectorAll('.userStatsPage');
    for (let i = pages.length - 1; i >= 0; i--) {
      if (!pages[i].classList.contains('hide')) {
        return pages[i];
      }
    }
    return pages[pages.length - 1] || null;
  }

  function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text == null ? '' : String(text);
    return div.innerHTML;
  }

  function normalizeKeys(value) {
    if (Array.isArray(value)) {
      return value.map(normalizeKeys);
    }
    if (value !== null && typeof value === 'object') {
      const out = {};
      Object.keys(value).forEach(function (k) {
        const camel = k.charAt(0).toLowerCase() + k.slice(1);
        out[camel] = normalizeKeys(value[k]);
      });
      return out;
    }
    return value;
  }

  function detectLang() {
    const userId = typeof ApiClient !== 'undefined' && typeof ApiClient.getCurrentUserId === 'function'
      ? (ApiClient.getCurrentUserId() || '')
      : '';
    const candidates = [];

    try {
      if (userId) {
        candidates.push(
          localStorage.getItem('displayLanguage-' + userId),
          localStorage.getItem(userId + '-displayLanguage'));
      }
      candidates.push(localStorage.getItem('displayLanguage'));
      Object.keys(localStorage).forEach(function (k) {
        if (k.toLowerCase().includes('language')) {
          candidates.push(localStorage.getItem(k));
        }
      });
    } catch {
      // localStorage may be blocked in restricted browser contexts.
    }

    if (typeof globalize !== 'undefined' && typeof globalize.getCurrentLocale === 'function') {
      candidates.push(globalize.getCurrentLocale());
    }
    candidates.push(
      document.documentElement?.lang,
      navigator.language);

    for (const element of candidates) {
      const val = String(element || '').trim().toLowerCase();
      if (!val) {
        continue;
      }
      const shortCode = val.split('-')[0].split('_')[0];
      if (shortCode) {
        return shortCode;
      }
    }
    return 'en';
  }

  function formatText(template) {
    const args = Array.prototype.slice.call(arguments, 1);
    return String(template || '').replace(/\{(\d+)\}/g, function (_, i) {
      return args[i] !== undefined ? args[i] : '';
    });
  }

  async function loadDict(lang) {
    if (!dictCache[lang]) {
      const url = ApiClient.getUrl('UserStats/Translations', { lang: lang });
      dictCache[lang] = await ApiClient.getJSON(url);
    }
    return dictCache[lang];
  }

  function setText(selector, value) {
    const page = getActivePage();
    if (!page) {
      return;
    }
    const el = page.querySelector(selector);
    if (el) {
      el.textContent = value;
    }
  }

  function applyStaticTexts(t) {
    const page = getActivePage();
    if (!page) {
      return;
    }
    setText('label[for="us-user"]', t.UserLabel);
    setText('label[for="us-year"]', t.YearLabel);
    setText('#us-series-wrap .sectionTitle', t.SeriesTitle);
    setText('#us-movies-wrap .sectionTitle', t.MoviesTitle);
    page.querySelectorAll('button[data-mode="time"] span').forEach(function (el) {
      el.textContent = t.ByTime;
    });
    page.querySelectorAll('button[data-mode="plays"] span').forEach(function (el) {
      el.textContent = t.ByPlays;
    });
  }

  function setLoading(active) {
    const page = getActivePage();
    const body = page ? page.querySelector('.content-primary') : null;
    if (body) {
      body.classList.toggle('us-loading', active);
    }
    if (typeof Dashboard !== 'undefined') {
      if (active && typeof Dashboard.showLoadingMsg === 'function') {
        Dashboard.showLoadingMsg();
      } else if (!active && typeof Dashboard.hideLoadingMsg === 'function') {
        Dashboard.hideLoadingMsg();
      }
    }
  }

  function clearReportView() {
    const page = getActivePage();
    currentReport = null;
    if (!page) {
      return;
    }
    setText('#us-hero-comment', '');
    setText('#us-series-sub', '');
    setText('#us-movies-sub', '');
    page.querySelector('#us-metrics').innerHTML = '';
    page.querySelector('#us-grid-series').innerHTML = '';
    page.querySelector('#us-grid-movies').innerHTML = '';
    page.querySelector('#us-series-wrap').style.display = 'none';
    page.querySelector('#us-movies-wrap').style.display = 'none';
  }

  function renderGrid(category, mode) {
    const page = getActivePage();
    if (!page) {
      return;
    }
    const container = page.querySelector('#us-grid-' + category);
    if (!container || !currentReport?.[category]) {
      return;
    }
    const items = currentReport[category][mode] || [];
    let base = ApiClient.serverAddress();
    while (base.endsWith('/')) {
      base = base.slice(0, -1);
    }
    const serverId = ApiClient.serverId();

    container.innerHTML = items.map(function (item, idx) {
      const title = escapeHtml(item.title);
      const timeStr = escapeHtml(item.timeStr);
      const playsStr = escapeHtml(item.playsStr);
      const relPoster = item.poster.charAt(0) === '/' ? item.poster : '/' + item.poster;
      const idMatch = relPoster.match(/^\/Items\/([^/]+)\//i);
      const itemId = idMatch ? idMatch[1] : '';
      const detailsHref = itemId
        ? '#/details?id=' + encodeURIComponent(itemId) + '&serverId=' + encodeURIComponent(serverId)
        : '';
      const cardContent =
        '<div class="cardScalable">' +
        '  <div class="cardImageContainer coveredImage defaultCardBackground">' +
        '    <img src="' + base + relPoster + '"' +
        '         alt="' + title + '"' +
        '         class="us-poster-img"' +
        '         loading="lazy"' +
        '         onerror="this.style.display=\'none\'">' +
        '    <div class="cardIndicators">' +
        '      <div class="countIndicator indicator">' + (idx + 1) + '</div>' +
        '    </div>' +
        '  </div>' +
        '</div>' +
        '<div class="cardFooter">' +
        '  <div class="cardText cardTextCentered cardText-first" title="' + title + '">' + title + '</div>' +
        '  <div class="cardText cardTextCentered cardText-secondary">' + timeStr + '</div>' +
        '  <div class="cardText cardTextCentered cardText-secondary">' + playsStr + '</div>' +
        '</div>';

      return (
        '<div class="card portraitCard">' +
        '  <div class="cardBox visualCardBox">' +
        (detailsHref
          ? '<a class="us-card-link" href="' + detailsHref + '" target="_blank" rel="noopener noreferrer" onclick="event.stopPropagation();" aria-label="' + title + '">' + cardContent + '</a>'
          : cardContent) +
        '  </div>' +
        '</div>'
      );
    }).join('');
  }

  async function loadReport() {
    const page = getActivePage();
    if (!page) {
      return;
    }
    const seq = ++requestSeq;
    const userSel = page.querySelector('#us-user');
    const userId = userSel.value;
    const year = page.querySelector('#us-year').value;
    const lang = detectLang();

    setLoading(true);
    try {
      clearReportView();

      const selectedName = userSel.options[userSel.selectedIndex]
        ? userSel.options[userSel.selectedIndex].text
        : '';
      if (selectedName) {
        document.title = selectedName + ' ' + year;
      }

      const results = await Promise.all([
        loadDict(lang),
        ApiClient.getJSON(ApiClient.getUrl('UserStats/Report', {
          userId: userId,
          year: year,
          lang: lang,
        })),
      ]);
      if (seq !== requestSeq) {
        return;
      }

      const t = results[0];
      const data = normalizeKeys(results[1]);

      applyStaticTexts(t);
      setText('#us-title', formatText(t.PageTitle, data.year));
      document.title = data.userName + ' ' + data.year;
      setText('#us-hero-comment', data.heroComment);

      currentReport = data;

      const stats = [
        {
          value: formatText(t.Duration, currentReport.totalH, currentReport.totalM),
          label: t.TotalWatchTime,
        },
        {
          value: currentReport.totalLaunches,
          label: currentReport.totalLaunchesLabel,
        },
        {
          value: currentReport.activeDays,
          label: currentReport.activeDaysLabel,
        },
        {
          value: currentReport.bestStreak + ' ' + currentReport.bestStreakUnit,
          label: currentReport.streakSub || t.BestStreakFallback,
        },
        {
          value: currentReport.eveningPct + '%',
          label: t.EveningLabel,
        },
        {
          value: currentReport.dataSource,
          label: t.DataSourceLabel,
        },
      ];

      page.querySelector('#us-metrics').innerHTML = stats.map(function (s) {
        return (
          '<div class="us-stat-card">' +
          '<div class="us-stat-value">' + escapeHtml(s.value) + '</div>' +
          '<div class="fieldDescription">' + escapeHtml(s.label) + '</div>' +
          '</div>'
        );
      }).join('');

      setText('#us-series-sub', currentReport.seriesSub);
      setText('#us-movies-sub', currentReport.moviesSub);
      page.querySelector('#us-series-wrap').style.display = currentReport.series.time.length ? '' : 'none';
      page.querySelector('#us-movies-wrap').style.display = currentReport.movies.time.length ? '' : 'none';

      applyModeButtons(page);
      renderGrid('series', normalizeMode(settings.sortMode.series));
      renderGrid('movies', normalizeMode(settings.sortMode.movies));
    } finally {
      if (seq === requestSeq) {
        setLoading(false);
      }
    }
  }

  async function initAndLoad(targetPage) {
    if (!targetPage) {
      return;
    }

    if (!targetPage.dataset.usBound) {
      targetPage.dataset.usBound = '1';
      applyModeButtons(targetPage);
      targetPage.querySelectorAll('.us-mode-buttons').forEach(function (group) {
        const category = group.dataset.target;
        group.querySelectorAll('button').forEach(function (btn) {
          btn.addEventListener('click', function () {
            const mode = normalizeMode(btn.dataset.mode);
            settings.sortMode[category] = mode;
            saveSettings(settings);
            applyModeButtons(targetPage);
            renderGrid(category, mode);
          });
        });
      });
    }

    const yearSel = targetPage.querySelector('#us-year');
    if (yearSel && !yearSel.options.length) {
      const nowYear = new Date().getFullYear();
      for (let y = nowYear; y >= nowYear - 4; y--) {
        yearSel.add(new Option(String(y), String(y)));
      }
    }

    const userSel = targetPage.querySelector('#us-user');
    if (userSel && !userSel.options.length) {
      clearReportView();
      setLoading(true);
      try {
        const users = normalizeKeys(
          await ApiClient.getJSON(ApiClient.getUrl('UserStats/Users'))
        );
        const currentId = String(ApiClient.getCurrentUserId() || '').toLowerCase();
        users.forEach(function (u) {
          const isCurrent = String(u.id || '').toLowerCase() === currentId;
          userSel.add(new Option(u.name, u.id, false, isCurrent));
        });
        userSel.addEventListener('change', loadReport);
        yearSel.addEventListener('change', loadReport);
      } catch (err) {
        setLoading(false);
        throw err;
      }
    }

    await loadReport();
  }

  document.addEventListener('pageshow', async function (e) {
    const matched = e.target?.closest('.userStatsPage');
    if (matched) {
      await initAndLoad(matched);
    }
  });

  void initAndLoad(getActivePage()).catch(function (err) {
    console.error('Failed to initialize UserStats page', err);
  });
})();
