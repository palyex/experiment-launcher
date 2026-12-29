-- AI Industry : exemplaires numérotés, communs à tous les joueurs du monde.
-- Ajout pur : aucune table existante n'est modifiée.
create table public.ai_industry_claims (
  item text not null,
  number int not null,
  owner bytea not null,            -- empreinte de la clé secrète du joueur, jamais la clé
  origin bytea,                    -- empreinte de l'adresse, pour limiter les abus
  created_at timestamptz not null default now(),
  primary key (item, number),
  unique (item, owner)
);
alter table public.ai_industry_claims enable row level security; -- aucune règle : on n'y accède que par les fonctions
revoke all on public.ai_industry_claims from anon, authenticated;

create table public.ai_industry_items (item text primary key, copies int not null check (copies > 0));
alter table public.ai_industry_items enable row level security;
revoke all on public.ai_industry_items from anon, authenticated;
insert into public.ai_industry_items values ('jojolebg35120', 50), ('code:ee21de289ffcf9f06e3abfb54678f85bfc34d877dc2acf6dc75484154d95069c', 2); -- le code du panneau admin n'est écrit que par son empreinte

-- Combien sont partis, et le numéro du joueur s'il en a déjà un.
create function public.ai_industry_stock(p_item text, p_key text) returns jsonb
language sql stable security definer set search_path to '' as $$
  select jsonb_build_object('copies', i.copies,
    'taken', (select count(*) from public.ai_industry_claims c where c.item = i.item),
    'mine', coalesce((select number from public.ai_industry_claims c where c.item = i.item and c.owner = sha256(convert_to(p_key, 'UTF8'))), 0))
  from public.ai_industry_items i where i.item = p_item
$$;

-- Réserve l'exemplaire suivant. Redemander rend le même numéro : une coupure de réseau ne fait rien perdre.
create function public.ai_industry_claim(p_item text, p_key text) returns jsonb
language plpgsql security definer set search_path to '' as $$
declare
  most int; n int; who bytea; place bytea;
begin
  if p_key is null or length(p_key) not between 32 and 128 then return jsonb_build_object('ok', false, 'why', 'key'); end if;
  who := sha256(convert_to(p_key, 'UTF8'));
  select copies into most from public.ai_industry_items where item = p_item for update; -- un joueur à la fois
  if most is null then return jsonb_build_object('ok', false, 'why', 'item'); end if;
  select number into n from public.ai_industry_claims where item = p_item and owner = who;
  if n is not null then return jsonb_build_object('ok', true, 'number', n); end if;
  place := sha256(convert_to('ai-industry:' || coalesce(split_part(current_setting('request.headers', true)::json ->> 'x-forwarded-for', ',', 1), ''), 'UTF8'));
  if (select count(*) from public.ai_industry_claims where item = p_item and origin = place) >= 2 then return jsonb_build_object('ok', false, 'why', 'limit'); end if;
  select count(*) + 1 into n from public.ai_industry_claims where item = p_item;
  if n > most then return jsonb_build_object('ok', false, 'why', 'empty'); end if;
  insert into public.ai_industry_claims (item, number, owner, origin) values (p_item, n, who, place);
  return jsonb_build_object('ok', true, 'number', n);
end $$;

revoke all on function public.ai_industry_stock(text, text), public.ai_industry_claim(text, text) from public;
grant execute on function public.ai_industry_stock(text, text), public.ai_industry_claim(text, text) to anon, authenticated;

-- 0.22 : le PC de la chaîne Palyex.
insert into public.ai_industry_items values ('palyex', 30);
